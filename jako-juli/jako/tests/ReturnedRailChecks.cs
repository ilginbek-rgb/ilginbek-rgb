using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        // At this height the ordinary planner has half a pixel of
        // clearance. Preserving the original clock would spend the margin.
        static Rect GuardStrip(int side){return new Rect(side*690-2,-237.78-8,4,8);}

        // Feed identical geometry to the installed support check and to
        // an independent timing trace. Neither observer steers this fixture.
        internal double[] RevisedTiming(Bird b,int side,double speed,bool depth,double shift,int reportTick){
            var axis=new Vector(side,0);
            var goal=new Point()+axis*800;
            SetupReturnedRail(b,goal,side,depth,false);
            ReplanClearance(goal,axis*speed,2);
            var installed=new FlightTiming();var separate=new FlightTiming();
            BeginShiftedTrace(homeFeet,goal,200,0);
            timing=new FlightTimingTrace(new Point(),goal,200,0,installed,3);
            var trace=new FlightTimingTrace(new Point(),goal,200,0,separate,3);
            var original=goal;
            var prior=new Point();
            double nearSpeed=0,reportSpeed=0,entry=0,localSpeed=0,exact=0;
            double relativeFrame=0,relativeSpeed=0;
            var priorGoal=goal;
            Vector olderGap=new Vector(),expectedGap=new Vector(),measuredGap=new Vector();
            int chord=0;
            bool continued=false;
            var seed=b.Seed;var decision=b.Mind.Intention;
            for(int i=1;i<=80;i++){
                double age=i/40.0;
                b.Elapsed=2+(int)(.325+age);b.Fraction=.325+age-(b.Elapsed-2);
                double phase=LegProgress(b);
                var pos=OnPath(goal,AirProgress(phase));
                displayed=pos-homeFeet;
                if(i==reportTick){
                    reportSpeed=(pos-prior).Length*40;
                    goal+=axis*shift;
                    Peer.Left=goal-new Vector(100,0);Peer.Right=goal+new Vector(100,0);
                    CheckSupport(b);
                    continued=gripClock.Active;
                    if(!Travelling||!outbound||Blocked||incoming.HasValue||(FlightGoal(b)-goal).Length>1e-8||
                        !ClearSweep(goal,phase)||b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=Act.Ucuyor||
                        b.Target!=Place.Suluk||b.Duration!=5||LegProgress(b)!=phase||
                        (pos-OnPath(goal,AirProgress(phase))).Length>1e-7)
                        throw new Exception("Invalid revised route");
                }
                // Observe both distances directly. These reports precede
                // the near boundary, so the endpoint is still in the
                // crossing frame even though it moved earlier in flight.
                double gap=(pos-goal).Length,oldGap=(prior-priorGoal).Length;
                if(oldGap>40&&gap<=40){
                    relativeFrame=age;relativeSpeed=40*(oldGap-gap);
                    // This fixture has equal steps. Continue the previous
                    // gap vector directly, independently of both speeds.
                    expectedGap=2*(priorGoal-prior)-olderGap;
                    measuredGap=goal-pos;
                }
                olderGap=priorGoal-prior;
                priorGoal=goal;
                // Independent bisection on the projected chord through the
                // original 5% boundary, not the new distance to the perch.
                if((prior-original).Length>40&&(pos-original).Length<=40){
                    double lo=0,hi=1;
                    for(int j=0;j<52;j++){
                        double m=(lo+hi)/2;
                        if((prior+(pos-prior)*m-original).Length>40)lo=m;else hi=m;
                    }
                    entry=(i-1+hi)/40;
                    nearSpeed=(pos-prior).Length*40;
                    chord=i;
                    // Sample the continuous geometry too. Moving the entry
                    // across a frame edge changes which chord is measured.
                    double low=phase-.025/LegSeconds(b),high=phase;
                    for(int j=0;j<52;j++){
                        double m=(low+high)/2;
                        if((OnPath(goal,AirProgress(m))-original).Length>40)low=m;else high=m;
                    }
                    exact=age-(phase-high)*LegSeconds(b);
                    double dt=1e-5/LegSeconds(b);
                    localSpeed=(OnPath(goal,AirProgress(high+dt))-OnPath(goal,AirProgress(high-dt))).Length/2e-5;
                }
                if(timing!=null)timing.Observe(pos,goal,age,i==80);
                trace.Observe(pos,goal,age,i==80);
                ObserveShiftedTrace(goal,age,false);
                prior=pos;
            }
            if((prior-goal).Length>1e-7||entry<=reportTick/40.0)throw new Exception("Missing crossing "+entry);
            if(timing!=null){
                timing.Observe(prior,goal,2.06,true);
                timing.Finish(installed,2.08,1);
            }
            ObserveShiftedTrace(goal,2.06,false);
            Touchdown=true;EndShiftedTrace(2.08);
            if(LastShiftedNear.HasValue!=LastRelativeApproach.HasValue)throw new Exception("Missing relative approach");
            if(LastRelativeApproach.HasValue){
                var match=LastRelativeApproach.Value;
                var residual=match.Residual.Value;
                if(Math.Abs(residual.ExpectedGap-expectedGap.Length)>1e-8||
                    Math.Abs(residual.ObservedGap-measuredGap.Length)>1e-8||
                    (residual.Relative-(expectedGap-measuredGap)).Length>1e-8)
                    throw new Exception("Prediction included a later sample");
                if(Math.Abs(match.To-relativeFrame)>1e-10||Math.Abs(match.From-relativeFrame+.025)>1e-10||
                    Math.Abs(match.Closing-relativeSpeed)>1e-8||Math.Abs(match.Anchor-relativeSpeed)>1e-8||
                    Math.Abs(match.Goal)>1e-8)throw new Exception("Retimed support displacement");
            }
            if(b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=Act.Ucuyor||b.Target!=Place.Suluk||
                b.Room.ApproachRemaining(2.08)!=null||b.Room.TouchdownRemaining(2.08)!=null)
                throw new Exception("Passive reading changed the route");
            trace.Observe(prior,goal,2.06,true);
            trace.Finish(separate,2.08,1);
            trace.Finish(separate,2.08,1);
            if(!installed.Valid()||!separate.Valid())throw new Exception("Bad timing memory");
            return new[]{speed,side,depth?1:0,reportTick/40.0,shift,reportSpeed,nearSpeed,entry,
                installed.Evidence[2],separate.Evidence[2],separate.Seconds[2],
                separate.Midflight==null?0:1,separate.Touchdown==null?0:1,chord,continued?1:0,exact,localSpeed,LastShiftedNear??0};
        }

        // Moving support oracle, independent of the reports fed to the
        // geometry every 25 ms. Preserve each segment before the next
        // report replaces the route. No controller reads this comparison.
        internal sealed class MovingGate {
            internal Point[] BirdPath=new Point[129];
            internal Point Start;
            internal Vector Drift,Peak;
            internal double Fixed,Entry,Late,Approach,Closing;
            internal Point Support(double t){
                double x=Math.Max(0,Math.Min(.2,t-1.5));
                return Start+Drift*x+Peak*(100*x*(.2-x));
            }
            // Only defined inside the report interval. The test parabola
            // reverses at 1.6 s and does not model either endpoint join.
            internal Vector Speed(double t){
                if(t<=1.5||t>=1.7)throw new ArgumentOutOfRangeException("t");
                return Drift+Peak*(200*(1.6-t));
            }
            // Uniform synchronous samples of a quadratic support trajectory.
            // Every three samples bound its derivative under bounded rounding.
            // Intersect those necessary intervals at each end of the final
            // frame. The derivative is linear throughout that frame.
            internal static int Direction(List<Point> supports,int hz,double grid){
                return Rates(supports,hz,grid,-1,0).Sign;
            }
            internal struct Bounds {
                internal bool Valid;
                internal double Low,High;
                internal int Sign {get{return !Valid?0:Low>0?1:High<0?-1:0;}}
            }
            // Time in frames relative to the final report. Intersect at
            // each time, then take the hull over the two possible extremes.
            internal static Bounds Rates(List<Point> supports,int hz,double grid,double first,double lastTime){
                int m=hz*75/1000,last=supports.Count-1;
                if(m<2||m>12||m*1000!=hz*75||last<m||!(grid>=0&&!double.IsInfinity(grid))||
                    !(first>=-1&&first<=lastTime&&lastTime<=0))return default(Bounds);
                var result=new Bounds();
                foreach(double t in new[]{first,lastTime}){
                    double low=double.NegativeInfinity,high=double.PositiveInfinity;
                    for(int i=-m;i<=-2;i++)for(int j=i+1;j<0;j++)for(int k=j+1;k<=0;k++){
                        double a=hz*(double)(2*t-j-k)/((i-j)*(i-k));
                        double b=hz*(double)(2*t-i-k)/((j-i)*(j-k));
                        double c=-a-b;
                        double x=supports[last+k].X;
                        double speed=a*(supports[last+i].X-x)+b*(supports[last+j].X-x);
                        double radius=.5*grid*(Math.Abs(a)+Math.Abs(b)+Math.Abs(c))+1e-7;
                        low=Math.Max(low,speed-radius);
                        high=Math.Min(high,speed+radius);
                    }
                    if(!(low<=high))return default(Bounds);
                    result.Low=result.Valid?Math.Min(result.Low,low):low;
                    result.High=result.Valid?Math.Max(result.High,high):high;
                    result.Valid=true;
                }
                return result;
            }
            // Conditional on a single approach with closing speed in the
            // specified range throughout. Allow changes inside a frame.
            // No constant-speed interpolation or reference entry is used.
            internal static Bounds Crossing(double before,double after,double margin,int hz,double slow,double fast){
                if(!(hz>0&&margin>=0&&slow>0&&fast>=slow&&!double.IsInfinity(fast)&&
                    before>40+margin&&after<40-margin&&after>=0))
                    return default(Bounds);
                double l=before-40,r=40-after;
                double from=Math.Max(-1+hz*(l-margin)/fast,-hz*(r+margin)/slow);
                double to=Math.Min(-1+hz*(l+margin)/slow,-hz*(r-margin)/fast);
                if(!(from<=to))return default(Bounds);
                return new Bounds{Valid=true,Low=from,High=to};
            }
            static Point Read(Point p,double grid){
                return grid==0?p:new Point(Math.Round(p.X/grid)*grid,Math.Round(p.Y/grid)*grid);
            }
            // Issue a forecast at each sufficiently observed outside sample.
            // Keep the latest one. A later inside sample selects the row
            // for scoring but cannot change a rate or a predicted time.
            internal struct Forecast {
                internal int Tick;
                internal double At,Outside,Previous,TwoPoint,Fit,TwoPointTime,FitTime;
                internal double Deceleration;
                internal double? ChangingTime,ChangingSpeed;
                internal double CurvatureRadius,GridGap,GridSpeed,GridSlowing;
                internal int UsedSamples;
                internal double? GridTime,GridClosing;
            }
            // Forecast from the measured gap, keeping distance rounding
            // identical to the constant-speed comparison. Select the first
            // root while still closing. Touching and reversing is not entry.
            internal static double? CrossingDelay(double gap,double speed,double slowing){
                if(!(gap>0&&speed>0&&SensoryTrace.Finite(slowing)))return null;
                double square=speed*speed-2*slowing*gap;
                if(!(square>0&&SensoryTrace.Finite(square)))return null;
                double delay=2*gap/(speed+Math.Sqrt(square));
                return delay>0&&SensoryTrace.Finite(delay)?(double?)delay:null;
            }
            // Straight relative axis in this fixture. Independent rounding
            // of both reported positions can move a range by one grid step.
            // Bound its effect on the fitted second derivative, without
            // assuming that the path itself is an exact quadratic.
            internal static double CurvatureError(int m,int hz,double grid){
                double norm=0,area=0;
                for(int i=0;i<=m;i++){
                    double x=i-.5*m,q=x*x-m*(m+2.0)/12;
                    norm+=q*q;area+=Math.Abs(q);
                }
                return 2*hz*hz*grid*area/norm;
            }
            static void Refit(List<Point> track,int hz,double grid,ref Forecast f){
                int shortSpan=hz*75/1000;
                f.CurvatureRadius=CurvatureError(shortSpan,hz,grid);
                f.UsedSamples=shortSpan+1;
                f.GridGap=f.Outside-40;f.GridSpeed=f.Fit;f.GridSlowing=f.Deceleration;
                f.GridTime=f.ChangingTime;f.GridClosing=f.ChangingSpeed;
                int m=track.Count-1;
                if(m<=shortSpan||Math.Abs(f.Deceleration)>f.CurvatureRadius)return;
                // Only extend within the known segment. Fit range, speed
                // and curvature together. Limit the endpoint correction
                // to the current reading's rounding interval.
                double total=0,slope=0,bend=0,n1=0,n2=0,mean=m*(m+2.0)/12;
                for(int i=0;i<=m;i++){
                    double x=i-.5*m,q=x*x-mean;
                    if(track[i].Y!=0)throw new Exception("Axial fixture only");
                    double z=Math.Abs(track[i].X)-f.Outside;
                    total+=z;slope+=x*z;bend+=q*z;n1+=x*x;n2+=q*q;
                }
                slope/=n1;bend/=n2;
                double change=total/(m+1)+.5*m*slope+(.25*m*m-mean)*bend;
                f.GridGap+=Math.Max(-grid,Math.Min(grid,change));
                f.GridSpeed=-hz*(slope+m*bend);f.GridSlowing=2*hz*hz*bend;
                f.UsedSamples=m+1;
                var delay=CrossingDelay(f.GridGap,f.GridSpeed,f.GridSlowing);
                f.GridTime=f.At+delay;f.GridClosing=f.GridSpeed-f.GridSlowing*delay;
            }
            static Forecast? Issue(List<Point> track,int hz,double grid,int j,double at,double prior){
                var v=GateVelocity(track,hz,75,1);
                if(!v.HasValue)return null;
                var relative=(Vector)track[track.Count-1];
                double d=relative.Length;
                double speed=Vector.Multiply(-relative/d,v.Value);
                double secant=hz*(prior-d);
                if(!(speed>0&&secant>0))throw new Exception("Non-closing fixture");
                // Two slopes of the same quadratic, evaluated one
                // frame apart. The second radial derivative also
                // includes a transverse term for off-axis motion.
                var acceleration=hz*(v.Value-GateVelocity(track,hz,75,0).Value);
                double transverse=Vector.CrossProduct(relative/d,v.Value);
                double slowing=Vector.Multiply(relative/d,acceleration)+transverse*transverse/d;
                var delay=CrossingDelay(d-40,speed,slowing);
                var last=new Forecast{Tick=j,At=at,Previous=prior,Outside=d,TwoPoint=secant,Fit=speed,
                    TwoPointTime=at+(d-40)/secant,FitTime=at+(d-40)/speed,Deceleration=slowing,
                    ChangingTime=at+delay,ChangingSpeed=speed-slowing*delay};
                Refit(track,hz,grid,ref last);
                return last;
            }
            // Fixed issue time. Positions before and including zero are
            // identical for every possible continuation. No later motion
            // selects which report to keep.
            internal static Forecast AtZero(int side,int hz,double grid,double gap,double speed,double slowing){
                var track=new List<Point>();
                for(int i=-hz/10;i<=0;i++){
                    double t=(double)i/hz;
                    var bird=new Point(side*((speed+2)*t-.5*(slowing+200)*t*t),0);
                    var rail=new Point(side*(40+gap+2*t-100*t*t),0);
                    track.Add((Point)(Read(bird,grid)-Read(rail,grid)));
                }
                double prior=((Vector)track[track.Count-2]).Length;
                return Issue(track,hz,grid,0,0,prior).Value;
            }
            internal Forecast BeforeEntry(int hz,int quarter,double grid,out double inside){
                int stride=640/hz;
                var track=new List<Point>();
                var last=new Forecast();
                double prior=0;
                for(int j=quarter*stride/4;j<BirdPath.Length;j+=stride){
                    double at=1.5+j/640.0;
                    var relative=Read(BirdPath[j],grid)-Read(Support(at),grid);
                    double d=relative.Length;
                    if(d<=40){
                        if(last.At==0||j!=last.Tick+stride)throw new Exception("No earlier forecast");
                        inside=d;
                        return last;
                    }
                    track.Add((Point)relative);
                    var estimate=Issue(track,hz,grid,j,at,prior);
                    if(estimate.HasValue)last=estimate.Value;
                    prior=d;
                }
                throw new Exception("Missing crossing report");
            }
            internal double[] Estimate(int hz,int quarter,bool rounded){
                return Estimate(hz,quarter,rounded?.25:0,false);
            }
            internal double[] Estimate(int hz,int quarter,double grid,bool bound,bool narrow=false){
                int stride=640/hz;
                var samples=new List<Point>();
                var supports=new List<Point>();
                var left=new Vector();
                for(int j=quarter*stride/4;j<BirdPath.Length;j+=stride){
                    double time=1.5+j/640.0;
                    var centre=Read(Support(time),grid);
                    supports.Add(centre);
                    var right=Read(BirdPath[j],grid)-centre;
                    samples.Add((Point)right);
                    if(left.Length>40&&right.Length<=40){
                        var step=right-left;
                        double lo=0,hi=1;
                        for(int k=0;k<52;k++){
                            double m=(lo+hi)/2;
                            if((left+step*m).Length>40)lo=m;else hi=m;
                        }
                        var towards=-(left+step*hi)/40;
                        var fit=GateVelocity(samples,hz,75,hi);
                        if(!fit.HasValue)throw new Exception("Short relative track");
                        // Both positions are rounded in two axes. A single
                        // crossing on this segment must be bracketed even
                        // after the full distance error is taken into account.
                        double margin=Math.Sqrt(2)*grid+1e-8;
                        bool bracket=left.Length>40+margin&&right.Length<40-margin;
                        if(narrow){
                            var interval=Crossing(left.Length,right.Length,margin,hz,130,460);
                            if(!interval.Valid)return null;
                            var whole=Rates(supports,hz,grid,-1,0);
                            var selected=Rates(supports,hz,grid,interval.Low,interval.High);
                            if(!whole.Valid||!selected.Valid)throw new Exception("Inconsistent support reports");
                            return new[]{time,left.Length,right.Length,time+interval.Low/hz,time+interval.High/hz,
                                whole.Low,whole.High,selected.Low,selected.High};
                        }
                        int sign=bound&&bracket?Direction(supports,hz,grid):0;
                        return new[]{time+(hi-1)/hz,Vector.Multiply(towards,step)*hz,
                            Vector.Multiply(towards,fit.Value),GateVelocity(supports,hz,75,hi).Value.X,
                            bracket?1:0,sign,time};
                    }
                    left=right;
                }
                throw new Exception("Missing relative entry");
            }
        }
        internal MovingGate MeasureMovingGate(Bird bird,int side,double speed,bool depth,double drift,double peak=0){
            var axis=new Vector(side,0);
            var goal=new Point()+axis*800;
            SetupReturnedRail(bird,goal,side,depth,false);
            ReplanClearance(goal,speed*axis,2);
            var g=new MovingGate{Start=goal,Drift=axis*drift,Peak=axis*peak};
            var seed=bird.Seed;var decision=bird.Mind.Intention;
            double initial=LegProgress(bird),seconds=LegSeconds(bird);
            Func<double,Point> path=t=>OnPath(goal,AirProgress(initial+t/seconds));
            for(int i=1;i<=8;i++){
                double from=1.5+(i-1)/40.0,end=1.5+i/40.0;
                for(int j=(i-1)*16+(i==1?0:1);j<=i*16;j++)
                    g.BirdPath[j]=path(1.5+j/640.0);
                for(int mode=0;mode<3;mode++){
                    // Original centre, time-aligned centre, one report late.
                    Func<double,Vector> delta=t=>(mode==0?g.Start:g.Support(t-(mode==2?.025:0)))-path(t);
                    if(delta(from).Length<=40||delta(end).Length>40)continue;
                    double lo=from,hi=end;
                    for(int k=0;k<52;k++){
                        double m=(lo+hi)/2;
                        if(delta(m).Length>40)lo=m;else hi=m;
                    }
                    if(mode==0)g.Fixed=hi;
                    if(mode==2)g.Late=hi;
                    if(mode!=1)continue;
                    g.Entry=hi;
                    double h=Math.Min(1e-5,.25*Math.Min(hi-from,end-hi));
                    if(h<1e-8)throw new Exception("Entry at report boundary");
                    var v=(path(hi+h)-path(hi-h))/(2*h);
                    var normal=delta(hi)/40;
                    g.Approach=Vector.Multiply(normal,v);
                    g.Closing=Vector.Multiply(normal,v-g.Speed(hi));
                    double radial=(delta(hi-h).Length-delta(hi+h).Length)/(2*h);
                    if(Math.Abs(radial-g.Closing)>1e-5)throw new Exception("Relative velocity");
                }
                bird.Elapsed=2+(int)(.325+end);bird.Fraction=.325+end-(bird.Elapsed-2);
                var pos=path(end);
                displayed=pos-homeFeet;
                goal=g.Support(end);
                Peer.Left=goal-new Vector(100,0);Peer.Right=goal+new Vector(100,0);
                CheckSupport(bird);
                if(!Travelling||!outbound||Blocked||incoming.HasValue||(FlightGoal(bird)-goal).Length>1e-8||
                    (path(end)-pos).Length>1e-7||LegSeconds(bird)!=seconds||bird.Action!=Act.Ucuyor||
                    bird.Seed!=seed||bird.Mind.Intention!=decision||bird.Target!=Place.Suluk)
                    throw new Exception("Unexpected geometry change");
            }
            return g;
        }

        // Least-squares velocity on the observed side of the crossing.
        // On this uniform grid x and x²-mean(x²) are orthogonal. Keep the
        // chord's entry time so only the estimate of velocity changes.
        internal static Vector? GateVelocity(List<Point> samples,int hz,int spanMs,double fraction){
            int ticks=hz*spanMs;
            if(ticks%1000!=0||ticks<2000||!(fraction>=0&&fraction<=1))return null;
            int m=ticks/1000;
            if(samples.Count<=m)return null;
            int first=samples.Count-1-m;
            Point last=samples[samples.Count-1];
            Vector linear=new Vector(),bend=new Vector();
            double a=0,b=0;
            for(int i=0;i<=m;i++){
                double x=i-.5*m,q=x*x-m*(m+2.0)/12;
                var p=samples[first+i]-last;
                linear+=x*p;bend+=q*p;
                a+=x*x;b+=q*q;
            }
            return hz*(linear/a+2*(.5*m-1+fraction)*bend/b);
        }
        // Replay the accepted geometry, keeping the support report on its
        // original clock. Only the observer changes rate and phase. No
        // sample from before the correction enters either estimate.
        internal double[] SampleGate(Bird b,double[] route,int hz,int quarter,double reference,bool quantized){
            var original=new Point(800*route[1],0);
            var goal=original+new Vector(route[1]*route[4],0);
            double end=LegProgress(b),seconds=LegSeconds(b);
            Func<double,Point> path=t=>OnPath(goal,AirProgress(end+(t-2)/seconds));
            double report=route[3];
            double common=(path(reference+1e-5)-path(reference-1e-5)).Length/2e-5;
            // A second pass rounds only the readings. Neither the path
            // nor the time of the report is allowed to change.
            Func<double,Point> read=t=>{
                var p=path(t);
                return quantized?new Point(Math.Round(p.X*4)/4,Math.Round(p.Y*4)/4):p;
            };
            double first=report+.25*quarter/hz;
            Point before=read(first),left=read(first+1.0/hz);
            var samples=new List<Point>{before,left};
            for(int j=2;first+(double)j/hz<=2;j++){
                double time=first+(double)j/hz;
                var right=read(time);
                samples.Add(right);
                if((left-original).Length>40&&(right-original).Length<=40){
                    // Fit through s=-1,0,1. The last point is the first
                    // inside the circle. No later frame is available.
                    var step=right-left;
                    var curve=.5*(step-(left-before));
                    var answer=new double[7];
                    answer[0]=common;
                    for(int i=0;i<2;i++){
                        var bend=curve*i;
                        double lo=0,hi=1;
                        for(int k=0;k<52;k++){
                            double s=(lo+hi)/2;
                            var pos=left+step*s+bend*(s*(s-1));
                            if((pos-original).Length>40)lo=s;else hi=s;
                        }
                        if(i==0){
                            var shortFit=GateVelocity(samples,hz,50,hi);
                            var wideFit=GateVelocity(samples,hz,75,hi);
                            if(!shortFit.HasValue||!wideFit.HasValue)
                                throw new Exception("Insufficient post-report history");
                            answer[5]=shortFit.Value.Length;answer[6]=wideFit.Value.Length;
                        }
                        answer[1+2*i]=time+(hi-1)/hz;
                        answer[2+2*i]=(step+(2*hi-1)*bend).Length*hz;
                    }
                    if(!quantized&&!(time-1.0/hz<=route[15]&&route[15]<=time))throw new Exception("Wrong crossing frame");
                    if(!quantized&&hz==40&&quarter==0&&
                        (Math.Abs(answer[1]-route[7])>1e-9||Math.Abs(answer[2]-route[6])>1e-6))
                        throw new Exception("Changed reference chord");
                    return answer;
                }
                before=left;left=right;
            }
            throw new Exception("Missing resampled crossing");
        }
        // Exercise the same observation hooks as a completed leg. The
        // synthetic point at t=.50 s crosses 95% of the original distance.
        internal enum ShiftCase {
            Observed,NoContact,Blocked,Deflected,Lost,Replaced,Recalibrated,Recovery,
            Drift,Fixed,AfterEntry,TimeGap,Conflict,Cumulative,AlreadyTimed,UnseenFinal,Expired
        }
        internal double? ShiftedObservation(ShiftCase mode){
            var original=new Point(100,0);
            ApproachSetup(original,0,1);
            outbound=true;supportSession="test-shift";
            Peer=new NeighbourHabitat{Session=supportSession,Body=Rect.Empty,Scale=1,Fixtures=new Rect[0]};
            var goal=original+new Vector(.75,0);
            homeFeet=new Point();
            BeginShiftedTrace(homeFeet,original,20,0);
            displayed=new Vector(60,0);
            if(mode==ShiftCase.Blocked)Blocked=true;
            if(mode==ShiftCase.Lost)Peer.Session="absent";
            if(mode==ShiftCase.Replaced)Peer.Session=supportSession="replacement";
            if(mode==ShiftCase.Recalibrated)SetAnchor(Place.Tunek,new Point(15,0));
            if(mode==ShiftCase.Recovery)recovering=true;
            if(mode==ShiftCase.Drift)goal=original+new Vector(1.51,0);
            if(mode==ShiftCase.Fixed||mode==ShiftCase.AfterEntry)goal=original;
            if(mode!=ShiftCase.TimeGap){
                ObserveShiftedTrace(goal,.25,mode==ShiftCase.Deflected);
                ObserveShiftedTrace(mode==ShiftCase.Conflict?original:goal,.25,false);
            }
            Blocked=recovering=false;Peer.Session=supportSession="test-shift";
            displayed=new Vector(95,0);
            if(mode==ShiftCase.Cumulative)goal=original+new Vector(1.6,0);
            if(mode==ShiftCase.Drift)goal=original+new Vector(.75,0);
            ObserveShiftedTrace(goal,.50,false);
            if(mode==ShiftCase.AfterEntry||mode==ShiftCase.Cumulative)goal=original+new Vector(.75,0);
            if(mode==ShiftCase.AlreadyTimed)timing=new FlightTimingTrace(homeFeet,original,20,0);
            displayed=goal-homeFeet;
            ObserveShiftedTrace(goal,.75,false);
            lastSupport=mode==ShiftCase.UnseenFinal?original:goal;
            Touchdown=mode!=ShiftCase.NoContact;
            EndShiftedTrace(mode==ShiftCase.Expired?1.151:.80);
            if(movingSupport!=null)throw new Exception("Stale approach");
            return LastShiftedNear;
        }
        void SetupReturnedRail(Bird b,Point goal,int side,bool depth,bool returning){
            ApproachSetup(goal,0,side);
            b.Action=Act.Ucuyor;b.Station=Place.Tunek;b.Target=Place.Suluk;
            b.Duration=5;b.Elapsed=2;b.Fraction=.325;
            outbound=true;perchStation=b.Target;supportSession="test-return";gripFraction=.5;
            to=goal-HomeAnchor(b.Target);lastSupport=goal;
            homeFeet=new Point();routeStart=footTurn=LegProgress(b);fromDepth=returning?150:0;toDepth=depth&&!returning?150:0;
            Peer=new NeighbourHabitat{Session=supportSession,Body=Rect.Empty,Scale=1,Fixtures=new Rect[0]};
        }

        // An airborne geometry only. Compare a stationary support with
        // repeated coordinates corrected before any flight time elapses.
        internal double[] ReturnedRail(Bird b,int side,double speed,int mode,int count,bool depth,bool returning=false,int scene=0,int slope=0,double alongStep=0,List<double[]> burst=null){
            var axis=slope==0?new Vector(side,0):new Vector(.8*side,.6*slope);
            var goal=new Point()+axis*800;
            SetupReturnedRail(b,goal,side,depth,returning);
            var neighbour=new Rect(side*(800+BoxSide+28)-BoxSide/2,-BoxSide,BoxSide,BoxSide);
            if(scene==1||scene==3)Peer.Body=neighbour;
            if(scene==2)Peer.Fixtures=new[]{new Rect(side*400-20,20,40,44)};
            ReplanClearance(goal,axis*speed,2);
            if(scene>0&&scene<4&&(plannedSolids.Length!=1||crossings.Count!=0||!ClearSweep(goal,routeStart,.5)))
                throw new Exception("Test solid intersects initial path");
            var seed=b.Seed;var decision=b.Mind.Intention;
            double first=0,advance=0,atSix=0;
            var samples=new List<double>();
            var times=mode==16?new[]{1.750,1.763,1.794,1.801,1.817}:
                mode==17?new[]{1.750,1.763,1.794,1.822}:mode==18?new[]{1.75}:null;
            for(int i=1;i<=(times==null?7:times.Length);i++){
                double age=times==null?.25*i:times[i-1];
                b.Elapsed=2+(int)(.325+age);b.Fraction=.325+age-(b.Elapsed-2);
                double phase=LegProgress(b);
                var pos=OnPath(goal,AirProgress(phase));
                double priorZ=DepthAt(AirProgress(phase));
                displayed=pos-homeFeet;
                if(i==6)atSix=pos.X*side;
                double dir,reach;FootApproach(b,phase,out dir,out reach);
                double stroke=StrokeTurns(b,phase);
                var expected=goal;
                if(mode==2)expected+=axis*(i%2==1?1:-1);
                var normal=new Vector(-axis.Y,axis.X);
                if(mode>=6&&mode<=8)expected+=(i%2==1?1:-1)*(mode==6?normal:axis*(mode==7?.75:1)+normal*.01);
                // Vary the seventh report around the speed guard. Estimate
                // the incoming tangent independently of the clock formula.
                double[] probe=null;
                if(mode>=11&&mode<=18){
                    expected+=(i%2==1?1:-1)*(mode>=15?axis*alongStep:normal);
                    if(i==7||times!=null){
                        if(mode==12)expected-=axis*.47;
                        if(mode==13)expected-=axis*.50;
                        if(mode==14)expected-=axis*.474+normal*.65;
                        var chord=expected-pos;
                        double z=toDepth-priorZ,along=Vector.Multiply(axis,chord);
                        double length=Math.Sqrt(chord.LengthSquared+z*z);
                        probe=new double[17];
                        probe[13]=age;probe[14]=mode;
                        probe[10]=slope;
                        probe[0]=Vector.Multiply(expected-goal,axis);
                        probe[1]=Vector.Multiply(expected-goal,normal);
                        for(int k=0;k<2;k++){
                            double dt=k==0?Math.Min(.025,(phase-routeStart)*LegSeconds(b)):1e-7;
                            double u=AirProgress(phase-dt/LegSeconds(b));
                            var step=pos-OnPath(goal,u);
                            double dz=priorZ-DepthAt(u);
                            if(k==1){probe[11]=Vector.Multiply(axis,step)/dt;probe[15]=dz/dt;}
                            probe[2+2*k]=(2-age)*Vector.Multiply(axis,step)/(dt*along);
                            probe[3+2*k]=(2-age)*Math.Sqrt(step.LengthSquared+dz*dz)/(dt*length);
                        }
                        probe[7]=speed;probe[8]=depth?1:0;probe[9]=side;
                    }
                }
                if(mode==9)expected+=normal*1.51;
                if(mode==10)expected+=axis*.75+normal*1.31;
                for(int pass=0;pass<=count;pass++){
                    var reported=pass==count?expected:goal+axis*(pass==0?1:-1)+new Vector(0,mode==1?.5:0);
                    Peer.Left=reported-new Vector(100,0);Peer.Right=reported+new Vector(100,0);
                    if(scene==3)Peer.Body=Rect.Offset(neighbour,0,i%2);
                    if(scene==4)Peer.Fixtures=new[]{GuardStrip(side)};
                    if(mode==3&&pass==count){
                        double y=StripEdge(lastSupport,side*430,44,PathSegments)-8;
                        Peer.Fixtures=new[]{new Rect(side*430-22,y,44,BoxSide)};
                    }
                    CheckSupport(b);
                }
                goal=expected;
                double after,offset;FootApproach(b,phase,out after,out offset);
                if(!Travelling||!outbound||Blocked||incoming.HasValue||(FlightGoal(b)-goal).Length>1e-8||
                    !ClearSweep(goal,phase)||b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=Act.Ucuyor||
                    b.Target!=Place.Suluk||b.Duration!=5||LegProgress(b)!=phase||
                    Math.Abs(after-dir)+Math.Abs(offset-reach)+Math.Abs(StrokeTurns(b,phase)-stroke)>1e-8)
                    throw new Exception("Changed grip, movement or clock");
                if(scene>=1&&scene<=3&&(plannedSolids.Length!=1||
                    plannedSolids[0]!=(scene==2?Peer.Fixtures[0]:Peer.Body)||!ClearSweep(goal,phase,.5)))
                    throw new Exception("Stale solid or margin");
                if(scene==4||scene==5){
                    bool clears=ClearSweep(goal,phase,.5,snapshot:new[]{GuardStrip(side)});
                    if(!direct.Swept||crossings.Count!=0||clears!=(scene==4)||gripClock.Active!=(scene==5))
                        throw new Exception("Retiming margin "+side+" / "+scene+" "+direct.Swept+" "+crossings.Count+" "+clears+" "+gripClock.Active);
                    return new[]{entryRate};
                }
                if(mode==3){
                    if(crossings.Count==0||plannedSolids.Length==0||routeStart!=phase)
                        throw new Exception("New solid lost when endpoint returned");
                    return new[]{(double)crossings.Count};
                }
                if(probe!=null){
                    probe[6]=gripClock.Active?1:0;
                    var u=AirProgress(phase+1e-7/LegSeconds(b));
                    probe[12]=Vector.Multiply(axis,OnPath(goal,u)-pos)/1e-7;
                    if(mode==18)probe[16]=(DepthAt(u)-priorZ)/1e-7;
                    if(times==null)return probe;
                    burst.Add(probe);
                    if((OnPath(goal,AirProgress(phase))-pos).Length>1e-8||
                        Math.Abs(DepthAt(AirProgress(phase))-priorZ)>1e-8)
                        throw new Exception("Jump during late correction");
                    if(i==times.Length){
                        if((OnPath(goal,AirProgress(FlightPath.Contact))-goal).Length>1e-8)
                            throw new Exception("Landing point changed");
                        return probe;
                    }
                    continue;
                }
                if(mode==15&&!gripClock.Active)throw new Exception("Early speed guard "+i);
                if(mode>=6&&mode<=8&&!gripClock.Lateral)
                    throw new Exception("Lateral speed guard "+i);
                var now=OnPath(goal,AirProgress(phase));
                if((now-pos).Length>1e-8||Math.Abs(DepthAt(AirProgress(phase))-priorZ)>1e-8)
                    throw new Exception("Discontinuous report");
                if(mode==9||mode==10){
                    if(gripClock.Active||routeStart!=phase)throw new Exception("Cross-track correction reused the clock");
                    return new[]{entryRate};
                }
                if(depth&&mode==2&&!gripClock.HasDepth)throw new Exception("Missing original arc");
                var next=OnPath(goal,AirProgress(phase+.010/5));
                if(i==1){first=next.X*side;advance=(next.X-pos.X)*side;}
                for(int j=1;j<=25;j++){
                    double u=AirProgress(phase+j*.01/5);
                    if(depth&&Math.Abs(TimeAtDistance(u)-(phase+j*.01/5-routeStart)/(FlightPath.Contact-routeStart))>1e-6)
                        throw new Exception("Spatial inverse");
                    var p=OnPath(goal,u);
                    samples.Add(p.X*side);samples.Add(p.Y);samples.Add(DepthAt(u));
                }
            }
            samples.InsertRange(0,new[]{(double)side,speed,mode,count,depth?1:0,first,advance,atSix,
                entryRate,routeStart,carriedTravel.X,footTurn,fromDepth});
            return samples.ToArray();
        }
    }

    public static partial class Checks
    {
        static double[][] GateSamplingRows(){return GateRates(new[]{40,80,160});}
        static double[][] GateSpanRows(){return GateRates(new[]{40,80,120,160});}
        static double[][] GateRates(int[] rates){
            var rows=new List<double[]>();
            foreach(int tick in new[]{40,60})foreach(int side in new[]{1,-1})
            foreach(bool depth in new[]{false,true})foreach(double speed in new[]{250,400,475}){
                // Freeze the reference before introducing a displacement.
                var a=Fresh();
                var fixedGoal=a.Room.RevisedTiming(a,side,speed,depth,0,tick);
                foreach(double shift in new[]{-.25,.25,1.5}){
                    var b=Fresh();
                    var moved=b.Room.RevisedTiming(b,side,speed,depth,shift,tick);
                    if(fixedGoal[5]!=moved[5])throw new Exception("Pre-report speed changed");
                    foreach(bool quantized in new[]{false,true})
                    foreach(int hz in rates)for(int q=0;q<4;q++){
                        var x=a.Room.SampleGate(a,fixedGoal,hz,q,fixedGoal[15],quantized);
                        var y=b.Room.SampleGate(b,moved,hz,q,fixedGoal[15],quantized);
                        rows.Add(new[]{speed,side,depth?1:0,tick/40.0,shift,hz,q*.25,
                            fixedGoal[15],moved[15],fixedGoal[16],moved[16],y[0],
                            x[1],y[1],x[2],y[2],x[3],y[3],x[4],y[4],quantized?.25:0,x[5],y[5],x[6],y[6]});
                    }
                }
            }
            return rows.ToArray();
        }
        static double[][] RevisedTimingRows(){
            var rows=new List<double[]>();
            foreach(int tick in new[]{40,60})foreach(int side in new[]{1,-1})
            foreach(bool depth in new[]{false,true})foreach(double speed in new[]{250,400,475})
            foreach(double shift in new[]{0,-.25,.25,1.5,1.51}){
                var b=Fresh();
                rows.Add(b.Room.RevisedTiming(b,side,speed,depth,shift,tick));
            }
            return rows.ToArray();
        }
        // Rotate the 800 px case to a 640 by 480 triangle. Compare the
        // full XY vector with the stationary path plus a separate sum
        // of endpoint corrections, never with the scalar engine clock.
        static double[][] SlopedGripRows(){
            var rows=new List<double[]>();
            foreach(int side in new[]{1,-1})
            foreach(int slope in new[]{-1,1})
            foreach(double speed in new[]{250.0,400,475})
            foreach(bool depth in new[]{false,true}){
                var b=Fresh();var control=b.Room.ReturnedRail(b,side,speed,0,0,depth,false,0,slope);
                foreach(int scene in new[]{0,3}){
                    var c=Fresh();
                    var moved=c.Room.ReturnedRail(c,side,speed,2,scene==0?0:2,depth,false,scene,slope);
                    double deviation=0,lateral=0,z=0,error=0,previous=0;
                    for(int j=1;j<=175;j++){
                        int p=13+3*(j-1);
                        double t=.25+.01*j,step=0;
                        for(int i=1;i<=7&&.25*i<=t;i++)
                            step+=(i%2==1?1:-1)*EndCorrection((t-.25*i)/(2-.25*i));
                        double dx=moved[p]-control[p],dy=moved[p+1]-control[p+1];
                        double distance=.8*moved[p]+slope*.6*moved[p+1];
                        if(!(distance>previous))throw new Exception("Retreat on slope");
                        previous=distance;
                        deviation=Math.Max(deviation,Math.Sqrt(dx*dx+dy*dy));
                        lateral=Math.Max(lateral,Math.Abs(.8*dy-slope*.6*dx));
                        error=Math.Max(error,Math.Max(Math.Abs(dx-.8*step),Math.Abs(dy-slope*.6*step)));
                        z=Math.Max(z,Math.Abs(moved[p+2]-control[p+2]));
                    }
                    int at=13+3*124;
                    rows.Add(new[]{(double)side,slope,speed,depth?1:0,scene,moved[at]*side,moved[at+1],
                        deviation,lateral,z,error,previous});
                }
            }
            return rows.ToArray();
        }
        static double[][] OccupiedGripRows(){
            var rows=new List<double[]>();
            foreach(int side in new[]{1,-1})
            foreach(double speed in new[]{250.0,400,475})
            foreach(bool depth in new[]{false,true}){
                var b=Fresh();var control=b.Room.ReturnedRail(b,side,speed,0,0,depth);
                foreach(int scene in new[]{1,2,3})
                foreach(int count in new[]{0,2}){
                    var c=Fresh();
                    var moving=c.Room.ReturnedRail(c,side,speed,2,count,depth,false,scene);
                    double forward=0,z=0,error=0;
                    for(int j=1;j<=175;j++){
                        int p=13+3*(j-1);
                        double t=.25+.01*j,x=control[p];
                        for(int i=1;i<=7&&.25*i<=t;i++)
                            x+=(i%2==1?1:-1)*EndCorrection((t-.25*i)/(2-.25*i));
                        error=Math.Max(error,Math.Abs(moving[p]-x));
                        forward=Math.Max(forward,Math.Abs(moving[p]-control[p]));
                        z=Math.Max(z,Math.Abs(moving[p+2]-control[p+2]));
                    }
                    rows.Add(new[]{(double)side,speed,depth?1:0,scene,count,control[7],moving[7],forward,z,error});
                }
            }
            return rows.ToArray();
        }
        static double[][] ReturnedRailRows(){
            var rows=new List<double[]>();
            foreach(int side in new[]{1,-1})
            foreach(double speed in new[]{400.0,250,475})
            foreach(bool depth in new[]{false,true})
            foreach(int mode in new[]{0,1,2})
            for(int count=0;count<=2;count++){
                var b=Fresh();
                rows.Add(b.Room.ReturnedRail(b,side,speed,mode,count,depth));
            }
            return rows.ToArray();
        }
        static void DepthContinuationChecks(){
            int verified=0;
            foreach(double speed in new[]{250.0,400,475})
            foreach(int side in new[]{-1,1})
            foreach(bool returning in new[]{false,true}){
                var b=Fresh();var c=Fresh();
                var fixedGrip=b.Room.ReturnedRail(b,side,speed,0,0,true,returning);
                var moving=c.Room.ReturnedRail(c,side,speed,2,2,true,returning);
                double last=0,z=returning?150:0;
                for(int j=1;j<=175;j++){
                    int p=13+3*(j-1);
                    double t=.25+.01*j,x=fixedGrip[p];
                    for(int i=1;i<=7&&.25*i<=t;i++)
                        x+=(i%2==1?1:-1)*EndCorrection((t-.25*i)/(2-.25*i));
                    if(!(Math.Abs(moving[p]-x)<1e-8&&Math.Abs(moving[p+2]-fixedGrip[p+2])<1e-8&&
                        moving[p]>last&&(returning?moving[p+2]<=z:moving[p+2]>=z)))
                        throw new Exception("Retargeting in depth "+speed+" at "+j);
                    last=moving[p];z=moving[p+2];verified++;
                }
                if(!Near(last,801)||!Near(z,returning?0:150)||
                    speed==400&&(!Near(moving[7],723.378886329303)||!Near(moving[6],4.83510208525)))
                    throw new Exception("Changed depth clock");
            }
            Check(verified==2100,
                "İleri ve geri derinlikte 2.100 konumda yalnız yatay kayma ekleniyor, kavrama anı ve derinlik korunuyor");
        }
        static void OccupiedGripChecks(){
            var rows=OccupiedGripRows();
            foreach(var r in rows)if(!(Near(r[7],1)&&r[8]<1e-8&&r[9]<1e-8))
                throw new Exception("Unrelated solid changed approach "+String.Join(",",r));
            foreach(int side in new[]{1,-1}){
                foreach(int scene in new[]{4,5}){
                    var b=Fresh();b.Room.ReturnedRail(b,side,475,2,0,true,false,scene);
                }
            }
            Check(rows.Length==72,"72 yaklaşmada yol dışındaki yüzeyler frenlemeyi sıfırlamıyor, dar aralıkta koruma payı geçerli kalıyor");
        }
        // Compare both screen coordinates against independently summed
        // changes. The reference does not use the movement clock's inverse.
        static double[][] LateralGripRows(){
            var rows=new List<double[]>();
            foreach(int side in new[]{1,-1})
            foreach(int slope in new[]{0,-1,1})
            foreach(double speed in new[]{250.0,400,475})
            foreach(bool depth in new[]{false,true}){
                var b=Fresh();var control=b.Room.ReturnedRail(b,side,speed,0,0,depth,false,0,slope);
                foreach(int scene in new[]{0,3})foreach(int mode in new[]{6,7,8}){
                    var c=Fresh();
                    var moved=c.Room.ReturnedRail(c,side,speed,mode,scene==0?0:2,depth,false,scene,slope);
                    double along=mode==6?0:mode==7?.75:1,across=mode==6?1:.01;
                    double x=slope==0?side:.8*side,y=.6*slope;
                    double peak=0,lateral=0,z=0,error=0,previous=0;
                    for(int j=1;j<=175;j++){
                        int p=13+3*(j-1);
                        double t=.25+.01*j,step=0;
                        for(int i=1;i<=7&&.25*i<=t;i++)
                            step+=(i%2==1?1:-1)*EndCorrection((t-.25*i)/(2-.25*i));
                        double dx=side*(moved[p]-control[p]),dy=moved[p+1]-control[p+1];
                        double distance=x*side*moved[p]+y*moved[p+1];
                        if(!(distance>previous))throw new Exception("Retreat on lateral correction");
                        previous=distance;
                        peak=Math.Max(peak,Math.Abs(x*dx+y*dy));
                        lateral=Math.Max(lateral,Math.Abs(x*dy-y*dx-across*step));
                        error=Math.Max(error,Math.Abs(x*dx+y*dy-along*step));
                        z=Math.Max(z,Math.Abs(moved[p+2]-control[p+2]));
                    }
                    int at=13+3*124;
                    rows.Add(new[]{(double)side,slope,speed,depth?1:0,scene,along,across,moved[at]*side,
                        moved[at+1],peak,lateral,z,error,previous});
                }
            }
            return rows.ToArray();
        }
        static double[][] BrakeTangentRows(){
            var rows=new List<double[]>();
            foreach(int side in new[]{1,-1}){
                foreach(bool depth in new[]{false,true})foreach(double speed in new[]{250.0,400,475}){
                    var b=Fresh();
                    rows.Add(b.Room.ReturnedRail(b,side,speed,11,0,depth));
                }
                for(int mode=12;mode<=14;mode++){
                    var b=Fresh();
                    rows.Add(b.Room.ReturnedRail(b,side,400,mode,0,false));
                }
            }
            return rows.ToArray();
        }
        static void BrakeTangentChecks(){
            var rows=BrakeTangentRows();
            int retained=0,both=0,full=0;
            foreach(var r in rows){
                if(!(r[2]>2.8&&r[3]>2.8))throw new Exception("Expected the mean to exceed the limit");
                if(r[4]<=2.8&&r[5]<=2.8)retained++;
                else if(r[4]>2.8&&r[5]>2.8)both++;
                else if(r[4]<2.8&&r[5]>2.8)full++;
                if((r[6]==1)!=(r[4]<=2.8&&r[5]<=2.8))throw new Exception("BrakeTangent guard "+String.Join(",",r));
            }
            Check(rows.Length==18&&retained==14&&both==2&&full==2,
                "18 frenleme örneğinde ortalama hız sınırı aşıyor, anlık hız 14 geçişe izin veriyor ve dördünü eliyor");
        }
        // Three nearby shifts at each entry speed. Both the delayed
        // secant and the derivative from a different arc segment can
        // overestimate the incoming speed at this depth.
        static double[][] DepthGuardRows(){
            var rows=new List<double[]>();
            double[] speed={250,325,400,475,525,560};
            double[] shift={-.598,-.544,-.489,-.434,-.398,-.3725};
            for(int j=0;j<speed.Length;j++)foreach(double offset in new[]{.01,0,-.01})
            foreach(int side in new[]{-1,1})foreach(int slope in new[]{0,1,-1})foreach(bool back in new[]{false,true}){
                var b=Fresh();
                b.Room.ReturnedRail(b,side,speed[j],18,slope==0?0:2,true,back,slope==0?0:3,
                    slope,shift[j]+(j==2&&offset<0?-.002:offset),rows);
                rows[rows.Count-1][14]=back?1:0;
            }
            return rows.ToArray();
        }
        static double[][] BurstRows(){
            var rows=new List<double[]>();
            foreach(int side in new[]{1,-1})foreach(int slope in new[]{0,1,-1})
            foreach(double speed in new[]{250.0,400,475})foreach(bool depth in new[]{false,true}){
                if(slope!=0&&depth)continue;
                var b=Fresh();
                b.Room.ReturnedRail(b,side,speed,16,slope==0?0:2,depth,false,slope==0?0:3,slope,.1,rows);
            }
            foreach(int side in new[]{1,-1}){
                var b=Fresh();
                b.Room.ReturnedRail(b,side,400,17,0,false,false,0,0,.1,rows);
            }
            return rows.ToArray();
        }
        static void DepthGuardChecks(){
            var rows=DepthGuardRows();
            int retained=0,spatial=0;
            foreach(var r in rows){
                bool admit=r[4]<=2.8&&r[5]<=2.8;
                if(!(r[2]>2.8&&r[3]>2.8&&admit==(r[6]==1)))
                    throw new Exception("Depth limit "+String.Join(",",r));
                if(admit){
                    if(!(Math.Abs(r[11]-r[12])<.001&&Math.Abs(r[15]-r[16])<.001&&
                        Math.Sign(r[15])==(r[14]==0?1:-1)))throw new Exception("Depth velocity");
                    retained++;
                }else if(r[4]<=2.8)spatial++;
            }
            Check(rows.Length==216&&retained==144&&spatial>=12,
                "Derinlik değişirken 216 düzeltmenin 144 tanesinde hız korunuyor, ileri hız tek başına yeterli sayılmıyor");
            var arc=new GripDepth(new[]{0.0,5,12,16,24},0,150);
            double[] knots={5,12,16},scales={.75,8.25/7,8.25/4,3.75/8};
            int checks=0;
            foreach(double dx in new[]{-1e-6,-1e-10,0,1e-10,1e-6}){
                for(int i=0;i<knots.Length;i++){
                    double a,b,gap=1-(knots[i]+dx)/24;
                    double u=arc.Position(gap,out a),v=arc.Position(gap,out b,true);
                    double expected=Math.Abs(dx)<1e-9?Math.Max(scales[i],scales[i+1]):scales[dx<0?i:i+1];
                    if(u!=v||!Near(b,expected)||b<a)throw new Exception("Arc edge "+i);
                    checks++;
                }
            }
            Check(checks==15,"Derinlik tablosunun düğümünde iki yandaki hız denetleniyor ve örnek konumu değişmiyor");
        }
        static void BurstChecks(){
            DepthGuardChecks();
            var rows=BurstRows();
            int retained=0;
            foreach(var r in rows){
                bool admit=r[4]<=2.8&&r[5]<=2.8;
                if(!(r[2]>2.8&&r[3]>2.8&&admit==(r[6]==1))||
                    !admit&&!(r[14]==17&&r[13]==1.822))throw new Exception("Late grip "+String.Join(",",r));
                if(admit){
                    if(!(Math.Abs(r[11]-r[12])<.001))throw new Exception("Late forward speed");
                    retained++;
                }
            }
            Check(rows.Length==128&&retained==126,
                "Geç başlayan düzensiz dal hareketinde 126 hız korunuyor, iki geçişte gerçek hız sınırı geçiyor");
        }
        static double[][] AlongBrakingRows(){
            var rows=new List<double[]>();
            foreach(int side in new[]{1,-1})foreach(int slope in new[]{0,1,-1})
            foreach(double speed in new[]{250.0,400,475})foreach(bool depth in new[]{false,true})
            foreach(double h in new[]{.1,-.1,.25,-.25,.4,-.4,.5,-.5}){
                var b=Fresh();
                rows.Add(b.Room.ReturnedRail(b,side,speed,15,slope==0?0:2,depth,false,slope==0?0:3,slope,h));
            }
            return rows.ToArray();
        }
        static void AlongBrakingChecks(){
            BurstChecks();
            var rows=AlongBrakingRows();
            int retained=0;
            foreach(var r in rows){
                bool admit=r[4]<=2.8&&r[5]<=2.8;
                if(!(r[2]>2.8&&r[3]>2.8&&admit==(r[6]==1))||
                    !admit&&!(Near(r[0],-.5)&&r[7]==475&&r[8]==0))
                    throw new Exception("Along braking ratios "+String.Join(",",r));
                if(admit){
                    if(!(Math.Abs(r[11]-r[12])<.001))throw new Exception("Velocity step "+String.Join(",",r));
                    retained++;
                }
            }
            Check(rows.Length==288&&retained==282,
                "288 küçük boyuna düzeltmede anlık hız 282 eğriyi koruyor, sınırı aşan altı durumda yeniden hesaplanıyor");
        }
        static void LateralGripChecks(){
            AlongBrakingChecks();
            BrakeTangentChecks();
            var rows=LateralGripRows();
            foreach(var r in rows){
                if(!Near(r[13],800+r[5]))throw new Exception("Lateral endpoint");
                if(!(Near(r[9],r[5])&&r[10]<1e-8&&r[11]<1e-8&&r[12]<1e-8))
                    throw new Exception("Lateral timing "+String.Join(",",r));
            }
            Check(rows.Length==216,
                "144 iki eksenli ve 72 salt yanal düzeltmede konum, derinlik ve frenleme süresi korunuyor");
        }
        static void SlopedGripChecks(){
            LateralGripChecks();
            var rows=SlopedGripRows();
            foreach(var r in rows){
                if(!(Near(r[7],1)&&r[8]<1e-8&&r[9]<1e-8&&r[10]<1e-8&&Near(r[11],801)))
                    throw new Exception("Rotated grip "+String.Join(",",r));
                if(r[2]==400&&r[3]==0&&(!Near(r[5]*r[0],580.366089179197)||!Near(r[6]*r[1],435.274566884398)))
                    throw new Exception("Diagonal at 1.5 s");
            }
            int controls=0;
            foreach(int side in new[]{1,-1})foreach(int slope in new[]{1,-1})
            foreach(bool depth in new[]{false,true})foreach(int mode in new[]{9,10}){
                var b=Fresh();b.Room.ReturnedRail(b,side,400,mode,0,depth,false,3,slope);
                controls++;
            }
            Check(rows.Length==48&&controls==16,
                "48 eğik yaklaşmada boyuna kayma taşınıyor, 16 büyük yanal değişimde yol yeniden hesaplanıyor");
        }
        static double[][] MovingGateRows(){
            var rows=new List<double[]>();
            foreach(double speed in new[]{250,400,475})foreach(bool depth in new[]{false,true})
            foreach(double drift in new[]{-6,0,6})foreach(int side in new[]{1,-1}){
                var b=Fresh();
                var g=b.Room.MeasureMovingGate(b,side,speed,depth,drift);
                foreach(bool rounded in new[]{false,true})foreach(int hz in new[]{40,80,160})
                for(int q=0;q<4;q++){
                    var x=g.Estimate(hz,q,rounded);
                    rows.Add(new[]{speed,depth?1:0,drift,side,g.Fixed,g.Entry,g.Late,g.Approach,g.Closing,
                        rounded?.25:0,hz,q*.25,x[0],x[1],x[2]});
                }
            }
            return rows.ToArray();
        }
        static double[][] TurningGateRows(){
            var rows=new List<double[]>();
            foreach(double speed in new[]{250,400,475})foreach(bool depth in new[]{false,true})
            foreach(double peak in new[]{-1,1})foreach(int side in new[]{1,-1}){
                var b=Fresh();
                var g=b.Room.MeasureMovingGate(b,side,speed,depth,0,peak);
                if(g.Support(1.7)!=g.Start)throw new Exception("Net support displacement");
                for(int j=0;j<=8;j++){
                    var actual=g.Support(1.5+j*.025)-g.Start;
                    if(Math.Abs(actual.X*side-peak*j*(8-j)/16)>1e-8)
                        throw new Exception("Packet displacement");
                }
                double v=g.Speed(g.Entry).X*side;
                double last=(g.Support(g.Entry)-g.Support(g.Entry-.025)).X*side*40;
                foreach(bool rounded in new[]{false,true})foreach(int hz in new[]{40,80,160})
                for(int q=0;q<4;q++){
                    var x=g.Estimate(hz,q,rounded);
                    rows.Add(new[]{speed,depth?1:0,peak,side,g.Fixed,g.Entry,g.Late,g.Approach,g.Closing,
                        rounded?.25:0,hz,q*.25,x[0],x[1],x[2],v,last,x[3]*side});
                }
            }
            return rows.ToArray();
        }
        static double[][] DirectionRows(){
            var rows=new List<double[]>();
            foreach(double speed in new[]{250,400,475})foreach(bool depth in new[]{false,true})
            foreach(double peak in new[]{-1,1})foreach(int side in new[]{1,-1}){
                var b=Fresh();
                var g=b.Room.MeasureMovingGate(b,side,speed,depth,0,peak);
                foreach(double step in new[]{0.0,1.0/256,1.0/64,1.0/16,.25})
                foreach(int hz in new[]{40,80,160})for(int q=0;q<4;q++){
                    var x=g.Estimate(hz,q,step,true);
                    // The reference is available only for scoring.
                    rows.Add(new[]{speed,depth?1:0,peak,side,step,hz,q*.25,g.Entry,x[0],
                        g.Speed(g.Entry).X*side,x[3]*side,x[4],x[5]*side,x[6]});
                }
            }
            return rows.ToArray();
        }
        static double[][] EntryBoundsRows(){
            var rows=new List<double[]>();
            foreach(double speed in new[]{250,400,475})foreach(bool depth in new[]{false,true})
            foreach(double peak in new[]{-1,1})foreach(int side in new[]{1,-1}){
                var b=Fresh();
                var g=b.Room.MeasureMovingGate(b,side,speed,depth,0,peak);
                // Verify the assumed speed range separately on a finer
                // reference grid. These samples never tighten the bounds.
                double prior=(g.Support(1.5)-g.BirdPath[0]).Length;
                for(int i=1;i<g.BirdPath.Length;i++){
                    double distance=(g.Support(1.5+i/640.0)-g.BirdPath[i]).Length;
                    double closing=640*(prior-distance);
                    if(!(closing>=130&&closing<=460))throw new Exception("Closing range "+closing);
                    prior=distance;
                }
                foreach(double step in new[]{0.0,1.0/256,1.0/64,1.0/16,.25})
                foreach(int hz in new[]{40,80,160})for(int q=0;q<4;q++){
                    var x=g.Estimate(hz,q,step,true,true);
                    var row=new double[19];
                    row[0]=speed;row[1]=depth?1:0;row[2]=peak;row[3]=side;row[4]=step;
                    row[5]=hz;row[6]=.25*q;row[7]=g.Entry;row[8]=g.Speed(g.Entry).X;
                    if(x!=null){row[9]=1;Array.Copy(x,0,row,10,x.Length);}
                    rows.Add(row);
                }
            }
            return rows.ToArray();
        }
        static double[][] BeforeEntryRows(){return ForecastRows(false);}
        static double[][] ChangingEntryRows(){return ForecastRows(true);}
        static double[][] GridEntryRows(){return ForecastRows(true,true);}
        static double[][] ForecastRows(bool changing,bool gridFit=false){
            var rows=new List<double[]>();
            foreach(double speed in new[]{250,400,475})foreach(bool depth in new[]{false,true})
            foreach(double peak in new[]{-1,1})foreach(int side in new[]{1,-1}){
                var b=Fresh();
                var g=b.Room.MeasureMovingGate(b,side,speed,depth,0,peak);
                foreach(double step in new[]{0.0,1.0/256,1.0/64,1.0/16,.25})
                foreach(int hz in new[]{40,80,160})for(int q=0;q<4;q++){
                    double inside;
                    var f=g.BeforeEntry(hz,q,step,out inside);
                    var after=g.Estimate(hz,q,step,false);
                    double d=(g.BirdPath[f.Tick]-g.Support(f.At)).Length;
                    // Decompose error into distance rounding and the effect
                    // of holding the forecast speed through the remaining
                    // approach. Only the scorer has the unrounded position.
                    double distanceError=(f.Outside-d)/f.Fit;
                    double rateError=(d-40)/f.Fit-(g.Entry-f.At);
                    if(gridFit){
                        if(!f.GridTime.HasValue)throw new Exception("No inward crossing in grid fixture");
                        rows.Add(new[]{speed,depth?1:0,peak,side,step,hz,q*.25,f.At,f.Outside-40,
                            f.Deceleration,f.CurvatureRadius,f.UsedSamples,f.GridGap,f.GridSpeed,f.GridSlowing,
                            f.FitTime,f.ChangingTime.Value,f.GridTime.Value,g.Entry,
                            f.ChangingSpeed.Value,f.GridClosing.Value,g.Closing});
                        continue;
                    }
                    if(changing){
                        if(!f.ChangingTime.HasValue)throw new Exception("No closing root in this fixture");
                        rows.Add(new[]{speed,depth?1:0,peak,side,step,hz,q*.25,f.At,f.Outside-40,
                            f.Fit,f.Deceleration,f.FitTime,f.ChangingTime.Value,g.Entry,
                            f.ChangingSpeed.Value,g.Closing,after[4]});
                        continue;
                    }
                    rows.Add(new[]{speed,depth?1:0,peak,side,step,hz,q*.25,f.At,f.Previous,f.Outside,inside,
                        f.TwoPoint,f.Fit,f.TwoPointTime,f.FitTime,g.Entry,g.Closing,after[0],
                        after[4],d,distanceError,rateError});
                }
            }
            return rows.ToArray();
        }
        static double[][] AfterReportRows(){
            var rows=new List<double[]>();
            foreach(int side in new[]{1,-1})foreach(int hz in new[]{40,80,160})
            foreach(double grid in new[]{0.0,1.0/256,1.0/64,1.0/16,.25})
            foreach(double speed in new[]{240,300,360})foreach(double a in new[]{600,1200})
            foreach(double baseMs in new[]{5,10,20}){
                double t=.001*baseMs;
                double gap=(speed-.5*a*t)*t;
                var f=RoomTravel.MovingGate.AtZero(side,hz,grid,gap,speed,a);
                foreach(double delta in new[]{-400,0,400}){
                    // Two separate positions for the reference. Only the
                    // support changes acceleration after the report.
                    Func<double,double> bird=u=>side*((speed+2)*u-.5*(a+200)*u*u);
                    Func<double,double> rail=u=>side*(40+gap+2*u-100*u*u+.5*delta*u*u);
                    Func<double,double> distance=u=>Math.Abs(rail(u)-bird(u));
                    double lo=0,hi=.04;
                    if(distance(lo)<=40||distance(hi)>=40)throw new Exception("Outside reference bracket");
                    for(int i=0;i<50;i++){
                        double m=(lo+hi)/2;
                        if(distance(m)>40)lo=m;else hi=m;
                    }
                    double closing=(distance(hi-1e-5)-distance(hi+1e-5))/2e-5;
                    // Sensitivity comparison only. The frozen estimate at
                    // zero does not get to see the imposed acceleration.
                    double change=f.GridSlowing+delta;
                    double informed=RoomTravel.MovingGate.CrossingDelay(f.GridGap,f.GridSpeed,change).Value;
                    rows.Add(new[]{(double)side,hz,grid,speed,a,baseMs,gap,delta,f.UsedSamples,
                        f.GridGap,f.GridSpeed,f.GridSlowing,f.GridTime.Value,f.GridClosing.Value,
                        informed,f.GridSpeed-change*informed,hi,closing});
                }
            }
            return rows.ToArray();
        }
        // The support's nominal drift and curvature are known in this
        // fixture. Its initial position is measured, not supplied. Intersect
        // the intervals implied by the rounded positions through issue.
        static RoomTravel.MovingGate.Bounds FirstChange(double[] before,double next,int hz,double grid){
            double intercept;
            return FirstChange(before,next,hz,grid,out intercept);
        }
        static RoomTravel.MovingGate.Bounds FirstChange(double[] before,double next,int hz,double grid,out double hi){
            double lo;
            return FirstChange(before,next,hz,grid,out hi,out lo);
        }
        static RoomTravel.MovingGate.Bounds FirstChange(double[] before,double next,int hz,double grid,out double hi,out double lo){
            lo=double.NegativeInfinity;hi=double.PositiveInfinity;
            const double tolerance=1e-10;
            for(int i=0;i<before.Length;i++){
                double t=(i+1-before.Length)/(double)hz;
                double start=before[i]-(2*t-100*t*t);
                lo=Math.Max(lo,start-.5*grid-tolerance);
                hi=Math.Min(hi,start+.5*grid+tolerance);
            }
            if(before.Length==0||!(lo<=hi))return default(RoomTravel.MovingGate.Bounds);
            double h=1.0/hz,corrected=next-(2*h-100*h*h);
            return new RoomTravel.MovingGate.Bounds{Valid=true,
                Low=2*(corrected-grid*.5-tolerance-hi)/(h*h),
                High=2*(corrected+grid*.5+tolerance-lo)/(h*h)};
        }
        static double[][] FirstReportRows(){
            var rows=new List<double[]>();
            foreach(var r in AfterReportRows()){
                int hz=(int)r[1];double h=1.0/hz,grid=r[2];
                // Only the issued estimate determines whether a follow-up
                // could still be useful. The scorer checks this afterwards.
                if(r[12]<=h)continue;
                double start=40+r[6],delta=r[7],side=r[0];
                Func<double,double> measured=t=>{
                    double x=side*(start+2*t-100*t*t+.5*delta*Math.Pow(Math.Max(0,t),2));
                    return side*(grid>0?Math.Round(x/grid)*grid:x);
                };
                var earlier=new double[hz/10+1];
                for(int i=0;i<earlier.Length;i++)earlier[i]=measured((i+1-earlier.Length)/(double)hz);
                var b=FirstChange(earlier,measured(h),hz,grid);
                if(!b.Valid)throw new Exception("Inconsistent support history");
                // Use the smallest change consistent with the positions.
                // Keeping zero in the interval leaves the forecast untouched.
                double estimate=b.Sign>0?b.Low:b.Sign<0?b.High:0;
                double slowing=r[11]+estimate;
                double time=RoomTravel.MovingGate.CrossingDelay(r[9],r[10],slowing).Value;
                rows.Add(new[]{side,(double)hz,grid,r[3],r[4],r[5],delta,h,b.Low,b.High,estimate,
                    r[12],time,r[16],r[13],r[10]-slowing*time,r[17]});
            }
            return rows.ToArray();
        }
        // Before issue the relative gap is quadratic. Each measured gap
        // is the difference of two rounded coordinates, so its error can
        // reach a full grid step. At positive times the middle Lagrange
        // coefficient is negative. Use its upper endpoint for a lower bound.
        static double RemainingFloor(double[] past,double grid,double changeLow,double at){
            double u=at/.05;
            double error=grid+1e-10;
            return .5*u*(u+1)*(past[0]-error)-u*(u+2)*(past[1]+error)+
                .5*(u+1)*(u+2)*(past[2]-error)+.5*changeLow*at*at;
        }
        static double[][] DeliveryMarginRows(){
            var rows=new List<double[]>();
            foreach(var r in FirstReportRows()){
                double side=r[0],grid=r[2],speed=r[3],a=r[4],t=.001*r[5];
                double gap=(speed-.5*a*t)*t;
                Func<double,double> read=x=>grid>0?Math.Round(x/grid)*grid:x;
                var past=new double[3];
                for(int i=0;i<3;i++){
                    double u=.05*(i-2);
                    double bird=read(side*((speed+2)*u-.5*(a+200)*u*u));
                    double rail=read(side*(40+gap+2*u-100*u*u));
                    past[i]=side*(rail-bird)-40;
                }
                foreach(double lag in new[]{0,1,2,3,3.7,4,5,6,7,7.3,8,9,10}){
                    double delivery=r[7]+lag*.001;
                    bool available=r[10]!=0&&delivery<Math.Min(r[11],r[12]);
                    double floor=RemainingFloor(past,grid,r[8],delivery);
                    bool use=available&&floor>0;
                    // Reference trajectory is for scoring only. The fixture
                    // remains strictly closing throughout these intervals.
                    bool late=delivery>=r[13];
                    double left=gap-speed*delivery+.5*(a+r[6])*delivery*delivery;
                    rows.Add(new[]{side,r[1],grid,speed,a,r[5],r[6],lag,delivery,floor,
                        available?1:0,use?1:0,late?1:0,left,r[14],r[15],r[16]});
                }
            }
            return rows.ToArray();
        }
        // At nonnegative times, each quadratic through three pre-issue
        // samples has interpolation weights +,-,+. Each triple bounds the
        // approaching point. Intersect their upper bounds without looking
        // at its future positions.
        static double PointCeiling(double[] x,int hz,double grid,double time){
            if(x.Length<3||hz<=0||grid<0||time<0)throw new ArgumentException("Point history");
            double at=x.Length-1+time*hz,error=.5*grid+1e-10;
            double hi=double.PositiveInfinity;
            for(int i=0;i<x.Length-2;i++)for(int j=i+1;j<x.Length-1;j++)for(int k=j+1;k<x.Length;k++){
                double a=(at-j)*(at-k)/((i-j)*(i-k));
                double b=(at-i)*(at-k)/((j-i)*(j-k));
                double c=(at-i)*(at-j)/((k-i)*(k-j));
                hi=Math.Min(hi,a*(x[i]+error)+b*(x[j]-error)+c*(x[k]+error));
            }
            return hi;
        }
        static double[][] JointMarginRows(){
            var rows=new List<double[]>();
            foreach(var r in DeliveryMarginRows()){
                int hz=(int)r[1];double side=r[0],grid=r[2],speed=r[3],a=r[4],t=r[5]*.001;
                double gap=(speed-.5*a*t)*t;
                Func<double,double> read=x=>grid>0?side*Math.Round(side*x/grid)*grid:x;
                var rail=new double[hz/10+1];var bird=new double[rail.Length];
                for(int i=0;i<rail.Length;i++){
                    double u=(i+1-rail.Length)/(double)hz;
                    rail[i]=read(40+gap+2*u-100*u*u);
                    bird[i]=read((speed+2)*u-.5*(a+200)*u*u);
                }
                // Synthetic measurement at h. Only this rounded position
                // can carry information about the change after issue.
                double h=1.0/hz,at=r[8],interceptHigh;
                double next=read(40+gap+2*h-100*h*h+.5*r[6]*h*h);
                var b=FirstChange(rail,next,hz,grid,out interceptHigh);
                if(!b.Valid||at<h)throw new Exception("Unavailable measurement");
                // The pre-issue intercept and the inferred acceleration
                // share one uncertainty. The coefficient on the intercept
                // is 1-(at/h)^2, so the largest intercept gives the lowest
                // possible rail position at and after h.
                double low=interceptHigh+2*at-100*at*at+.5*b.Low*at*at;
                double top=PointCeiling(bird,hz,grid,at);
                double floor=Math.Max(r[9],low-top-40);
                bool accept=r[10]==1&&floor>0;
                rows.Add(new[]{side,(double)hz,grid,speed,a,r[5],r[6],r[7],r[9],low-top-40,
                    r[10],r[11],accept?1:0,r[12],r[13],r[14],r[15],r[16]});
            }
            return rows.ToArray();
        }
        // The acceleration change can begin anywhere from issue to the
        // first report h. Bound its magnitude by limit in this fixture.
        // Work in coordinates with the nominal drift and curvature removed.
        static double DelayedFloor(double lo,double hi,double lowerReport,double h,double extra,double limit){
            if(!(h>0&&extra>=0&&limit>0&&lo<=hi))throw new ArgumentException("Onset interval");
            double y=Math.Max(lowerReport,lo-.5*limit*h*h);
            if(y>hi){
                // Positive displacement grows least for the earliest onset.
                double ratio=1+extra/h;
                return hi+(y-hi)*ratio*ratio;
            }
            // For a negative change with duration q by h, half the
            // magnitude times q^2 cannot exceed hi-y. The largest possible
            // speed loss at h is therefore limit times the duration below.
            double duration=Math.Min(h,Math.Sqrt(2*(hi-y)/limit));
            return y-limit*extra*(duration+.5*extra);
        }
        // After removing nominal drift, the perturbation starts with zero
        // velocity. For a fixed final velocity the largest displacement
        // puts +limit first and -limit in the last q seconds, because earlier
        // acceleration has greater weight. Thus even a reversal is covered.
        static double ReversalFloor(double lo,double hi,double lowerReport,double h,double extra,double limit){
            if(!(h>0&&extra>=0&&limit>0&&lo<=hi))throw new ArgumentException("Reversal interval");
            double span=.5*limit*h*h;
            double y=Math.Max(lowerReport,lo-span);
            if(!(y<=hi+span))throw new ArgumentException("Inconsistent report");
            double q=Math.Min(h,Math.Sqrt((hi+span-y)/limit));
            return y+limit*extra*(h-2*q-.5*extra);
        }
        static double[][] DelayedChangeRows(){return ChangeScheduleRows(false);}
        static double[][] ReversalRows(){return ChangeScheduleRows(true);}
        static double[][] ChangeScheduleRows(bool reverse){
            var rows=new List<double[]>();
            foreach(var r in AfterReportRows()){
                int hz=(int)r[1];double h=1.0/hz;
                if(r[12]<=h||(reverse&&r[7]==0))continue;
                double side=r[0],grid=r[2],speed=r[3],a=r[4],gap=r[6],delta=r[7];
                Func<double,double> read=x=>grid>0?side*Math.Round(side*x/grid)*grid:x;
                var rail=new double[hz/10+1];var bird=new double[rail.Length];
                for(int i=0;i<rail.Length;i++){
                    double u=(i+1-rail.Length)/(double)hz;
                    rail[i]=read(40+gap+2*u-100*u*u);
                    bird[i]=read((speed+2)*u-.5*(a+200)*u*u);
                }
                var past=new double[3];
                for(int i=0;i<3;i++){
                    int k=i*hz/20;
                    past[i]=rail[k]-bird[k]-40;
                }
                foreach(double lag in new[]{0,1,2,3,3.7,4,5,6,7,7.3,7.36,8,9,10}){
                    if(!reverse&&lag==7.36)continue;
                    double extra=lag*.001,at=h+extra;
                    double top=PointCeiling(bird,hz,grid,at);
                    double nominal=2*at-100*at*at;
                    for(int step=0;step<=4;step++){
                        // The onset and true acceleration enter the synthetic
                        // measurement and score only, never the estimate.
                        double onset=.25*step*h,q=h-onset;
                        double first=reverse?delta:0,changeAtSwitch=reverse?-2*delta:delta;
                        double next=read(40+gap+2*h-100*h*h+
                            .5*first*h*h+.5*changeAtSwitch*q*q);
                        double high,low;
                        var b=FirstChange(rail,next,hz,grid,out high,out low);
                        if(!b.Valid)throw new Exception("Inconsistent report");
                        double change=b.Sign>0?b.Low:b.Sign<0?b.High:0;
                        double predicted=RoomTravel.MovingGate.CrossingDelay(r[9],r[10],r[11]+change).Value;
                        bool available=b.Sign!=0&&at<Math.Min(predicted,r[12]);
                        double old=Math.Max(RemainingFloor(past,grid,b.Low,at),
                            high+nominal+.5*b.Low*at*at-top-40);
                        double y=next-(2*h-100*h*h)-grid*.5-1e-10;
                        double floor=DelayedFloor(low,high,y,h,extra,400)+nominal-top-40;
                        if(reverse){
                            old=floor;
                            floor=ReversalFloor(low,high,y,h,extra,400)+nominal-top-40;
                        }
                        double remaining=gap-speed*at+.5*(a+first)*at*at+
                            .5*changeAtSwitch*(at-onset)*(at-onset);
                        rows.Add(new[]{side,(double)hz,grid,speed,a,r[5],delta,lag,step*.25,at,
                            old,floor,remaining,available?1:0,available&&old>0?1:0,available&&floor>0?1:0});
                    }
                }
            }
            return rows.ToArray();
        }
        // The last camera capture cannot reveal an additional acceleration
        // of the approaching point during delivery. Bound the extra travel
        // without using the sign chosen by the synthetic scorer.
        static double[][] ApproachChangeRows(){
            var rows=new List<double[]>();
            foreach(var r in ReversalRows()){
                double lag=.001*r[7],time=r[9],switchAt=r[8]/r[1];
                double floor=r[11]-.5*400*lag*lag;
                bool safe=r[13]==1&&floor>0;
                double before=r[3]-r[4]*time+r[6]*(time-2*switchAt);
                foreach(double gain in new[]{-400,0,400}){
                    double gap=r[12]-.5*gain*lag*lag;
                    double closing=before+gain*lag;
                    rows.Add(new[]{r[0],r[1],r[2],r[3],r[4],r[5],r[6],r[7],r[8],gain,
                        closing,r[11],floor,gap,r[15],safe?1:0});
                }
            }
            return rows.ToArray();
        }
        // The extra speed starts at zero. At time s it cannot exceed
        // either limit*s or upper+limit*(lag-s), since it must still
        // reach the reported interval at delivery. Integrate their minimum.
        static double TravelCeiling(double lag,double observed,double width,double limit,double age=0){
            if(!(lag>=0&&width>=0&&limit>0&&age>=0&&age<=lag))throw new ArgumentException("Speed interval");
            double span=(lag-age)*limit;
            double upper=Math.Min(span,observed+width*.5+1e-10);
            if(!(upper>=Math.Max(-span,observed-width*.5-1e-10)))throw new ArgumentException("Speed report");
            double drop=span-upper;
            // After the measurement, extra speed can increase again.
            // Start the unobserved tail at the largest feasible speed.
            return .5*span*(lag-age)-drop*drop/(4*limit)+age*(upper+.5*limit*age);
        }
        static double[][] SpeedBinRows(){
            var rows=new List<double[]>();
            foreach(var r in ApproachChangeRows()){
                var result=new double[24];
                Array.Copy(r,result,16);
                double extra=.001*r[7];
                for(int k=0;k<4;k++){
                    double width=1<<k;
                    // Acceleration is used by the synthetic instrument only.
                    // The estimator receives an isolated rounded speed change.
                    double observed=width*Math.Round(r[9]*extra/width);
                    double lower=r[11]-TravelCeiling(extra,observed,width,400);
                    result[16+2*k]=lower;
                    result[17+2*k]=r[14]==1&&lower>0?1:0;
                }
                rows.Add(result);
            }
            return rows.ToArray();
        }
        // Differentiate each quadratic interpolant beyond its last
        // sample. The coefficients have signs +, -, +. Intersect the
        // resulting speed intervals before using the endpoint report.
        static void SpeedBounds(double[] x,int hz,double grid,double time,out double low,out double high){
            if(x.Length<3||hz<=0||grid<0||time<0)throw new ArgumentException("Point history");
            double at=x.Length-1+time*hz,error=.5*grid+1e-10;
            low=double.NegativeInfinity;high=double.PositiveInfinity;
            for(int i=0;i<x.Length-2;i++)for(int j=i+1;j<x.Length-1;j++)for(int k=j+1;k<x.Length;k++){
                double a=hz*(2*at-j-k)/((i-j)*(i-k));
                double b=hz*(2*at-i-k)/((j-i)*(j-k));
                double c=hz*(2*at-i-j)/((k-i)*(k-j));
                low=Math.Max(low,a*(x[i]-error)+b*(x[j]+error)+c*(x[k]-error));
                high=Math.Min(high,a*(x[i]+error)+b*(x[j]-error)+c*(x[k]+error));
            }
            if(low>high)throw new ArgumentException("Incompatible history");
        }
        static double[][] TotalSpeedRows(){return SpeedAgeSchedule(new[]{0});}
        static double[][] AgedSpeedRows(){return SpeedAgeSchedule(new[]{2,5});}
        static double[][] PairedSpeedRows(){return SpeedAgeSchedule(new[]{5},true);}
        // Integral of the highest feasible speed between two fixed values.
        // Accelerate up to the intersection with the backward braking line.
        static double PeakTravel(double v,double w,double seconds,double limit){
            double difference=w-v;
            return .5*(v+w)*seconds+.25*limit*seconds*seconds-.25*difference*difference/limit;
        }
        static double PairedTravel(double lag,double age,double limit,
            double firstLow,double firstHigh,double lastLow,double lastHigh){
            var bound=PossibleTravel(lag,age,limit,firstLow,firstHigh,lastLow,lastHigh);
            if(!bound.HasValue)throw new ArgumentException("Incompatible speed readings");
            return bound.Value;
        }
        static double? PossibleTravel(double lag,double age,double limit,
            double firstLow,double firstHigh,double lastLow,double lastHigh){
            if(!(lag>=age&&age>=0&&limit>0))throw new ArgumentException("Reading time");
            double sample=lag-age;
            firstLow=Math.Max(-limit*sample,firstLow);firstHigh=Math.Min(limit*sample,firstHigh);
            lastLow=Math.Max(-limit*lag,lastLow);lastHigh=Math.Min(limit*lag,lastHigh);
            // The upper endpoints may not be reachable from each other.
            // Cap them in both directions before integrating either piece.
            double first=Math.Min(firstHigh,lastHigh+limit*age);
            double last=Math.Min(lastHigh,firstHigh+limit*age);
            if(!(first>=firstLow&&last>=lastLow))return null;
            return PeakTravel(0,first,sample,limit)+PeakTravel(first,last,age,limit);
        }
        // The sender reports age in integer milliseconds. Only these
        // three ages are possible. No bound between them is assumed.
        static double[] DiscreteTravel(double lag,double[] ages,double[] low,double[] high,
            double endLow,double endHigh,double earlier,double latest,double width){
            double radius=.5*width+1e-10;
            double end=TravelCeiling(lag,latest-.5*(endLow+endHigh),width+endHigh-endLow,400);
            double worst=double.NegativeInfinity,central=end;
            int feasible=0;
            for(int j=0;j<ages.Length;j++){
                var distance=PossibleTravel(lag,ages[j],400,earlier-radius-high[j],earlier+radius-low[j],
                    latest-radius-endHigh,latest+radius-endLow);
                if(!distance.HasValue)continue;
                feasible++;
                worst=Math.Max(worst,distance.Value);
                if(j==1)central=distance.Value;
            }
            // Ignore an inconsistent earlier reading, never choose the most
            // favourable candidate. The endpoint remains independently usable.
            return new[]{end,feasible>0?worst:end,central,(double)feasible};
        }
        static double[][] DiscreteSpeedRows(){
            var rows=new List<double[]>();
            foreach(var r in ApproachChangeRows()){
                int hz=(int)r[1];
                double side=r[0],grid=r[2],speed=r[3],a=r[4],lag=r[7]*.001;
                var x=new double[hz/10+1];
                for(int i=0;i<x.Length;i++){
                    double u=(i+1-x.Length)/(double)hz;
                    double pos=(speed+2)*u-.5*(a+200)*u*u;
                    x[i]=grid>0?side*Math.Round(side*pos/grid)*grid:pos;
                }
                var ages=new double[3];var low=new double[3];var high=new double[3];
                for(int j=0;j<3;j++){
                    ages[j]=Math.Min(lag,(4+j)*.001);
                    SpeedBounds(x,hz,grid,1.0/hz+lag-ages[j],out low[j],out high[j]);
                }
                double endLow,endHigh;
                SpeedBounds(x,hz,grid,1.0/hz+lag,out endLow,out endHigh);
                var result=new double[46];
                Array.Copy(r,result,16);
                for(int k=0;k<6;k++){
                    int actual=k%3,offset=16+5*k;
                    double width=k<3?1:4;
                    // The actual age is available to the instrument and
                    // the reference only. The estimator gets all candidates.
                    double sample=lag-ages[actual];
                    double earlier=width*Math.Round((speed+2-(a+200)*(1.0/hz+sample)+r[9]*sample)/width);
                    double latest=width*Math.Round((speed+2-(a+200)*(1.0/hz+lag)+r[9]*lag)/width);
                    var bound=DiscreteTravel(lag,ages,low,high,endLow,endHigh,earlier,latest,width);
                    double radius=.5*width+1e-10;
                    double known=PairedTravel(lag,ages[actual],400,earlier-radius-high[actual],
                        earlier+radius-low[actual],latest-radius-endHigh,latest+radius-endLow);
                    for(int j=0;j<3;j++)result[offset+j]=r[11]-bound[j];
                    result[offset+3]=r[11]-known;
                    result[offset+4]=bound[3];
                }
                rows.Add(result);
            }
            return rows.ToArray();
        }
        // A rounded speed can have any age from 4 to 6 ms. The nominal
        // velocity is affine, so interpolate its outer bounds at the
        // two ends of the interval. Within each cell transfer the unknown
        // residual to its midpoint using the extra acceleration limit.
        struct SpeedInterval {
            internal double Lag,First,Last,Low0,Low1,High0,High1,EndLow,EndHigh;
            internal double Travel(double earlier,double latest,double width,int cells){
                if(cells<=0)throw new ArgumentOutOfRangeException("cells");
                const double limit=400;
                double radius=.5*width+1e-10;
                double worst=double.NegativeInfinity;
                for(int i=0;i<cells;i++){
                    double a=i/(double)cells,b=(i+1)/(double)cells;
                    double from=First+(Last-First)*a,to=First+(Last-First)*b;
                    double low=Low0+(Low1-Low0)*(Low1<Low0?b:a);
                    double high=High0+(High1-High0)*(High1<High0?a:b);
                    double margin=radius+limit*(to-from)*.5;
                    double age=Math.Max(0,Lag-.5*(from+to));
                    var candidate=PossibleTravel(Lag,age,limit,earlier-margin-high,earlier+margin-low,
                        latest-radius-EndHigh,latest+radius-EndLow);
                    if(candidate.HasValue)worst=Math.Max(worst,candidate.Value);
                }
                return double.IsNegativeInfinity(worst)?
                    TravelCeiling(Lag,latest-.5*(EndLow+EndHigh),width+EndHigh-EndLow,limit):worst;
            }
        }
        static double[][] ContinuousSpeedRows(){
            var rows=new List<double[]>();
            foreach(var r in ApproachChangeRows()){
                int hz=(int)r[1];
                double side=r[0],grid=r[2],speed=r[3],a=r[4],lag=r[7]*.001;
                var x=new double[hz/10+1];
                for(int i=0;i<x.Length;i++){
                    double u=(i+1-x.Length)/(double)hz;
                    double pos=(speed+2)*u-.5*(a+200)*u*u;
                    x[i]=grid>0?side*Math.Round(side*pos/grid)*grid:pos;
                }
                var span=new SpeedInterval{Lag=lag,First=Math.Max(0,lag-.006),Last=Math.Max(0,lag-.004)};
                SpeedBounds(x,hz,grid,1.0/hz+span.First,out span.Low0,out span.High0);
                SpeedBounds(x,hz,grid,1.0/hz+span.Last,out span.Low1,out span.High1);
                SpeedBounds(x,hz,grid,1.0/hz+lag,out span.EndLow,out span.EndHigh);
                var result=new double[58];
                Array.Copy(r,result,16);
                for(int k=0;k<2;k++){
                    double width=k==0?1:4;
                    double latest=width*Math.Round((speed+2-(a+200)*(1.0/hz+lag)+r[9]*lag)/width);
                    int start=16+21*k;
                    result[start]=r[11]-TravelCeiling(lag,latest-.5*(span.EndLow+span.EndHigh),
                        width+span.EndHigh-span.EndLow,400);
                    for(int j=0;j<5;j++){
                        // Only the test instrument and reference know this age.
                        double age=Math.Min(lag,(4+.5*j)*.001),t=lag-age;
                        double earlier=width*Math.Round((speed+2-(a+200)*(1.0/hz+t)+r[9]*t)/width);
                        int o=start+1+4*j;
                        result[o]=r[11]-span.Travel(earlier,latest,width,1);
                        result[o+1]=r[11]-span.Travel(earlier,latest,width,8);
                        result[o+2]=r[11]-span.Travel(earlier,latest,width,16);
                        double lo,hi,radius=.5*width+1e-10;
                        SpeedBounds(x,hz,grid,1.0/hz+t,out lo,out hi);
                        result[o+3]=r[11]-PairedTravel(lag,age,400,earlier-radius-hi,earlier+radius-lo,
                            latest-radius-span.EndHigh,latest+radius-span.EndLow);
                    }
                }
                rows.Add(result);
            }
            return rows.ToArray();
        }
        // A matched capture, then ten milliseconds with no more observations.
        // Relative speed is positive throughout this synthetic interval.
        static double[][] EntrySpeedRows(){
            var rows=new List<double[]>();
            foreach(var r in ApproachChangeRows()){
                if(r[7]!=0)continue;
                double v=r[10],g=r[13],d=r[4]-r[6]-r[9];
                const double end=.010;
                var row=new double[20];Array.Copy(r,row,16);
                row[16]=g-v*end+.5*d*end*end;row[17]=v-d*end;
                row[18]=row[19]=-1;
                if(g>0&&row[16]<=0){
                    // Rationalized smaller positive root, also valid at d=0.
                    double time=2*g/(v+Math.Sqrt(v*v-2*d*g));
                    row[18]=1000*time;row[19]=v-d*time;
                }
                rows.Add(row);
            }
            return rows.ToArray();
        }
        // A single hidden reversal after capture. This solver uses only
        // synthetic point geometry and never supplies a flight command.
        static double[] SwitchedEntry(double gap,double v,double d,double first,double turn){
            const double horizon=.010;
            if(!(turn>=0&&turn<=horizon&&gap>0&&v>0&&v-(d+Math.Abs(first))*horizon>0))
                throw new ArgumentOutOfRangeException();
            double at=0;
            for(int part=0;part<2;part++){
                double dt=part==0?turn:horizon-turn;
                double slow=d+(part==0?-first:first);
                double travel=dt*(v-.5*slow*dt);
                if(travel>=gap){
                    double endSpeed=Math.Sqrt(v*v-2*slow*gap);
                    return new[]{1000*(at+2*gap/(v+endSpeed)),endSpeed};
                }
                gap-=travel;v-=slow*dt;at+=dt;
            }
            return new[]{-1.0,-1.0};
        }
        static double[][] SwitchedEntryRows(){
            var rows=new List<double[]>();
            var prior=EntrySpeedRows();
            for(int i=1;i<prior.Length;i+=3){
                var neutral=prior[i];var fast=prior[i+1];var slow=prior[i-1];
                foreach(double gain in new[]{-400.0,400.0}){
                    var r=new double[26];Array.Copy(neutral,r,20);
                    r[9]=gain;
                    var actual=SwitchedEntry(r[13],r[10],r[4]-r[6],gain,.003);
                    // While closing, d(v²)/dx=2a. Integrating between the
                    // same two positions bounds speed even for varying a.
                    r[20]=fast[18];r[21]=slow[18];r[22]=slow[19];r[23]=fast[19];
                    r[24]=actual[0];r[25]=actual[1];
                    rows.Add(r);
                }
            }
            return rows.ToArray();
        }
        // A new rounding of the measured gap only. The original grid
        // belongs to the earlier synthetic perch samples.
        static double[] GapEnvelope(double measured,double width,double v,double d,double speedWidth=0){
            const double end=.010;
            double low=Math.Max(0,measured-width/2),high=measured+width/2;
            double fast=d-400,slow=d+400;
            // The quantization errors are independent. Require the whole
            // admissible speed interval to stay positive through the horizon.
            double lower=v-speedWidth/2,upper=v+speedWidth/2;
            if(!(width>0&&measured>=0&&speedWidth>=0&&lower>0&&lower-slow*end>0))
                throw new ArgumentOutOfRangeException();
            var bounds=new[]{low,high,0.0,-1,-1,-1,-1};
            if(low==0)bounds[2]=2; // The point could already be on the line.
            else if(low>end*(upper-.5*fast*end))bounds[2]=1;
            else if(high>end*(lower-.5*slow*end))bounds[2]=3;
            else{
                // At a fixed gap the extreme constant accelerations are
                // sharp. With an unknown gap the speed extrema may both
                // occur at the farther edge if the fastest case speeds up.
                double quickest=Math.Sqrt(upper*upper-2*fast*low);
                double slowest=Math.Sqrt(lower*lower-2*slow*high);
                bounds[3]=2000*low/(upper+quickest);
                bounds[4]=2000*high/(lower+slowest);
                bounds[5]=slow>=0?slowest:Math.Sqrt(lower*lower-2*slow*low);
                bounds[6]=fast>=0?quickest:Math.Sqrt(upper*upper-2*fast*high);
            }
            return bounds;
        }
        static double[][] RoundedGapRows(){
            var rows=new List<double[]>();var prior=EntrySpeedRows();
            for(int i=1;i<prior.Length;i+=3)foreach(double width in new[]{.25,.5,1.0,2.0}){
                var r=prior[i];var row=new double[25];Array.Copy(r,row,16);
                row[16]=width;row[17]=Math.Floor(r[13]/width+.5)*width;
                var bounds=GapEnvelope(row[17],width,r[10],r[4]-r[6]);
                Array.Copy(bounds,0,row,18,bounds.Length);rows.Add(row);
            }
            return rows.ToArray();
        }
        static double[][] RoundedPairRows(){
            var rows=new List<double[]>();
            foreach(var r in RoundedGapRows())foreach(double step in new[]{4,16,64}){
                var row=new double[30];Array.Copy(r,row,18);
                double reported=Math.Floor(r[10]/step+.5)*step;
                var bounds=GapEnvelope(r[17],r[16],reported,r[4]-r[6],step);
                Array.Copy(bounds,0,row,18,7);
                row[25]=step;row[26]=reported;row[27]=reported-step/2;row[28]=reported+step/2;
                row[29]=r[20];rows.Add(row);
            }
            return rows.ToArray();
        }
        // A second distance report, not a velocity sensor. Assume constant
        // relative slowing during the lookback only. After capture allow the
        // same changes in closing speed as in the other entry comparisons.
        static double[][] PairedGapRows(){return GapHistory(0);}
        static double[][] ChangingGapRows(){return GapHistory(400);}
        static double[][] IntervalGapRows(){
            var rows=new List<double[]>();
            foreach(double errorMs in new[]{.5,1,2})rows.AddRange(GapHistory(400,errorMs));
            return rows.ToArray();
        }
        static double[][] GapHistory(double uncertainty,double errorMs=0){
            var rows=new List<double[]>();
            foreach(var r in RoundedGapRows())foreach(double ms in new[]{25,40}){
                var row=new double[errorMs>0?32:31];Array.Copy(r,row,18);
                if(errorMs>0)row[31]=errorMs;
                double h=ms/1000,d=r[4]-r[6],step=r[16],low=r[18],high=r[19];
                double previous=r[13]+h*(r[10]+.5*d*h);
                // Synthetic decimal half-grid ties round to the larger report.
                double prior=step*(double)Math.Floor((decimal)previous/(decimal)step+.5m);
                // Keep exactly the same observations. Unknown slowing q
                // in the past contributes integral((h-t)*q(-t),0,h)/h
                // to the measured mean speed. The kernel is nonnegative.
                // Only the interval between samples is uncertain. Verify
                // decreasing speed with duration even for the smallest
                // displacement and most negative admissible slowing.
                double shortH=(ms-errorMs)/1000,longH=(ms+errorMs)/1000;
                double near=prior-step/2-high,far=prior+step/2-low;
                if(!(shortH>0&&longH>=shortH&&near>0&&near/(longH*longH)+.5*(d-uncertainty)>0))
                    throw new ArgumentOutOfRangeException("errorMs");
                double lower=near/longH-.5*(d+uncertainty)*longH;
                double upper=far/shortH-.5*(d-uncertainty)*shortH;
                var bounds=GapEnvelope(r[17],step,(lower+upper)/2,d,upper-lower);
                row[30]=bounds[6];
                // For prior U and present X, v=(U-X)/h-d*h/2. At constant
                // slowing c the derivative of v^2-2cX in X is -2(v/h+c).
                // Check its sign even for the most rapid acceleration.
                if(!(lower+Math.Min(shortH*(d-400),longH*(d-400))>=0))
                    throw new ArgumentOutOfRangeException();
                if(bounds[2]==0){
                    bounds[5]=Math.Sqrt(lower*lower-2*(d+400)*high);
                    bounds[6]=Math.Sqrt(upper*upper-2*(d-400)*low);
                }
                Array.Copy(bounds,0,row,18,7);
                row[25]=ms;row[26]=previous;row[27]=prior;row[28]=lower;row[29]=upper;
                rows.Add(row);
            }
            return rows.ToArray();
        }
        // A third distance at exactly twice the lookback. Both intervals
        // share the current gap. The necessary constraints below allow
        // different slowing histories, so these remain outer bounds.
        static void ThirdSpeed(double[] r,double x,out double lower,out double upper){
            double h=r[25]/1000,d=r[4]-r[6],step=r[16],u=r[27],w=r[32];
            lower=Math.Max((u-step/2-x)/h-(d+400)*h/2,(w-step/2-x)/(2*h)-(d+400)*h);
            upper=Math.Min((u+step/2-x)/h-(d-400)*h/2,(w+step/2-x)/(2*h)-(d-400)*h);
        }
        static double[][] ThirdGapRows(){
            var rows=new List<double[]>();
            foreach(var prior in ChangingGapRows()){
                var r=new double[36];Array.Copy(prior,r,prior.Length);
                double h=r[25]/1000,d=r[4]-r[6],step=r[16],u=r[27],fast=d-400,slow=d+400;
                r[31]=r[13]+2*h*(r[10]+d*h);
                double w=r[32]=step*(double)Math.Floor((decimal)r[31]/(decimal)step+.5m);
                r[33]=prior[20];r[34]=prior[18];r[35]=prior[19];
                // Remove X where either lower speed exceeds the other
                // upper speed. Keep the two original gap bounds for audit.
                double low=Math.Max(prior[18],2*(u-step/2)-(w+step/2)+(2*fast-slow)*h*h);
                double high=Math.Min(prior[19],2*(u+step/2)-(w-step/2)+(2*slow-fast)*h*h);
                if(!(high>low))throw new Exception("Inconsistent third gap");
                double lower,upper,unused;
                ThirdSpeed(r,high,out lower,out unused);
                ThirdSpeed(r,low,out unused,out upper);
                // Each speed envelope has slope -1/h or -1/(2h).
                // Check monotonicity on both pieces of the fast bound.
                if(lower+Math.Min(h*fast,2*h*fast)<0)throw new Exception("Third speed slope");
                var bounds=GapEnvelope((low+high)/2,high-low,(lower+upper)/2,d,upper-lower);
                r[30]=bounds[6];
                if(bounds[2]==0){
                    bounds[5]=Math.Sqrt(lower*lower-2*slow*high);
                    bounds[6]=Math.Sqrt(upper*upper-2*fast*low);
                }
                r[28]=lower;r[29]=upper;
                Array.Copy(bounds,0,r,18,7);rows.Add(r);
            }
            return rows.ToArray();
        }
        // Slowing deviation m is a triangle-weighted average over the
        // latest h seconds and the preceding k seconds. The rising edge
        // of this triangle carries h/(h+k) of its mass. To maximize the
        // first ramp moment, put +400 nearest the present, then -400.
        static double RampMaximum(double m,double h,double k){
            if(Math.Abs(m)>400+1e-8)throw new ArgumentOutOfRangeException("m");
            double fraction=Math.Max(0,1+m/400);
            double split=h==k?fraction:fraction*(h+k)/(2*h);
            if(split>=1)return 200;
            double remaining=1-Math.Sqrt(split);
            return 200-400*remaining*remaining;
        }
        static double SharedSpeed(double x,double u,double w,double step,double h,double d,bool slow){
            return GapSpeed(x,u,w,step,h,h,d,slow);
        }
        static double GapSpeed(double x,double u,double w,double step,double h,double k,double d,bool slow){
            // At fixed x the minimum speed uses the smallest feasible u
            // and then largest w. Reverse both choices for the maximum.
            // Retain the original arithmetic on an equally spaced grid.
            double q=slow?1:-1,t=h+k,scale=t*h*k/2;
            double limit=(d+q*400)*(h==k?h*h:scale);
            double first=u-q*step/2,prior=w-q*step/2;
            double edge=h==k?(prior+x-limit)/2:(h*prior+k*x-limit)/t;
            first=slow?Math.Max(first,edge):Math.Min(first,edge);
            double second=w+q*step/2;
            edge=h==k?2*first-x+limit:(t*first-k*x+limit)/h;
            second=slow?Math.Min(second,edge):Math.Max(second,edge);
            double m=(h==k?(second-2*first+x)/(h*h):(h*second-t*first+k*x)/scale)-d;
            return (first-x)/h-h*(d/2+q*RampMaximum(q*m,h,k));
        }
        static double[][] SharedGapRows(){return SharedHistory(false);}
        static double[][] UnevenGapRows(){return SharedHistory(true);}
        static double[][] SharedHistory(bool uneven){
            var rows=new List<double[]>();
            var baseline=uneven?SharedGapRows():ThirdGapRows();
            foreach(var prior in baseline){
                var r=new double[uneven?42:41];Array.Copy(prior,r,prior.Length);
                double h=r[25]/1000,d=r[4]-r[6],step=r[16],u=r[27],w=r[32],fast=d-400,slow=d+400;
                double k=h;
                double low=Math.Max(r[34],2*u-w-1.5*step+fast*h*h);
                double high=Math.Min(r[35],2*u-w+1.5*step+slow*h*h);
                if(uneven){
                    r[41]=65-r[25];k=r[41]/1000;
                    double t=h+k,scale=h*k*t/2;
                    r[31]=r[13]+t*(r[10]+.5*d*t);
                    w=r[32]=step*(double)Math.Floor((decimal)r[31]/(decimal)step+.5m);
                    // (h*w - t*u + k*x) / scale is the mean slowing.
                    low=Math.Max(r[34],(t*(u-step/2)-h*(w+step/2)+scale*fast)/k);
                    high=Math.Min(r[35],(t*(u+step/2)-h*(w-step/2)+scale*slow)/k);
                }
                if(!(high>low))throw new Exception("Inconsistent distances");
                double lower=GapSpeed(high,u,w,step,h,k,d,true),upper=GapSpeed(low,u,w,step,h,k,d,false);
                // The middle gap is fixed or changes at rate k/(h+k).
                // Both envelopes decrease at least 1/(h+k) per pixel.
                if(lower+Math.Min(0,(h+k)*fast)<0)throw new Exception("Shared speed slope");
                var bounds=GapEnvelope((low+high)/2,high-low,(lower+upper)/2,d,upper-lower);
                r[30]=bounds[6];
                if(bounds[2]==0){
                    bounds[5]=Math.Sqrt(lower*lower-2*slow*high);
                    bounds[6]=Math.Sqrt(upper*upper-2*fast*low);
                }
                r[36]=prior[20];r[37]=prior[18];r[38]=prior[19];r[39]=prior[28];r[40]=prior[29];
                r[28]=lower;r[29]=upper;
                Array.Copy(bounds,0,r,18,7);rows.Add(r);
            }
            return rows.ToArray();
        }
        static void CheckGapRange(double[] r,double k){
            int kind=(int)r[20];double h=r[25]/1000,d=r[4]-r[6];
            foreach(double x in new[]{r[18],r[13],r[19]}){
                double a=GapSpeed(x,r[27],r[32],r[16],h,k,d,true);
                double b=GapSpeed(x,r[27],r[32],r[16],h,k,d,false);
                if(a>b+1e-6||a<r[28]-1e-6||b>r[29]+1e-6||x==r[13]&&(r[10]<a-1e-6||r[10]>b+1e-6))
                    throw new Exception("Inferred speeds");
                if(kind!=0&&kind!=1)continue;
                foreach(double v in new[]{a,b})foreach(double offset in new[]{-400.0,400.0})
                foreach(double change in new[]{.003,.010}){
                    var t=SwitchedEntry(x,v,d,offset,change);
                    if(kind==0&&!(t[0]>=r[21]-1e-7&&t[0]<=r[22]+1e-7&&
                        t[1]>=r[23]-1e-6&&t[1]<=r[24]+1e-6)||kind==1&&t[0]>=0)
                        throw new Exception("Inferred crossing range");
                }
            }
        }
        // The distances are measured at capture, not at delivery.
        // Keep the crossing speeds coupled to the same closing histories
        // while moving the start of the 10 ms observation window.
        static int AtDelivery(double low,double first,double last,double age,double error){
            if(low==0)return 0;                    // contact possible at capture
            if(last<=age-error)return 1;           // all already crossed
            if(first<=age+error)return 2;          // possibly crossed
            if(last<=age-error+10)return 3;        // all ahead, all within 10 ms
            return first>age+error+10?4:5;         // beyond or unresolved
        }
        static double[][] DeliveryGapRows(){
            var rows=new List<double[]>();
            foreach(var r in UnevenGapRows())foreach(double age in new[]{2.0,5,8}){
                const double error=.5;
                double fast=r[4]-r[6]-400,slow=fast+800;
                double low=r[18],high=r[19],v=r[28],u=r[29];
                if(v-slow*.0185<=0)throw new Exception("Nonmonotone approach");
                double quick=Math.Sqrt(u*u-2*fast*low),late=Math.Sqrt(v*v-2*slow*high);
                // Check the physical roots for the entire fixture.
                if(!(quick>0&&late>0))throw new Exception("Missing crossing root");
                double first=2000*low/(u+quick),last=2000*high/(v+late);
                int exact=AtDelivery(low,first,last,age,0);
                int kind=AtDelivery(low,first,last,age,error);
                rows.Add(new[]{r[0],r[1],r[16],r[32],r[27],r[17],r[25],r[41],r[4]-r[6],
                    low,high,v,u,age,error,first,last,exact,kind,
                    kind==3?first-age-error:-1,kind==3?last-age+error:-1,
                    kind==3?late:-1,kind==3?quick:-1});
            }
            return rows.ToArray();
        }
        // A receipt timestamp can lag acquisition. Model only a common
        // shift on all three observations, leaving both spacings exact.
        static double[][] ReceiptGapRows(){
            var rows=DeliveryGapRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];Array.Resize(ref r,26);
                double youngest=r[13]-r[14],oldest=r[13]+r[14]+2;
                if(r[11]-(r[8]+400)*(oldest+10)*.001<=0)throw new Exception("Approach reversed");
                int kind=AtDelivery(r[9],r[15],r[16],(oldest+youngest)/2,(oldest-youngest)/2);
                r[17]=r[18];r[18]=kind;
                r[19]=kind==3?r[15]-oldest:-1;r[20]=kind==3?r[16]-youngest:-1;
                if(kind!=3)r[21]=r[22]=-1;
                r[23]=2;r[24]=youngest;r[25]=oldest;
                rows[i]=r;
            }
            return rows;
        }
        // Two discrete latency states per measurement. A late capture
        // changes its two adjacent intervals with opposite signs. Keep
        // each feasible history paired with its own age and crossing speed.
        static double[][] JitterGapRows(){return DelayCases(false);}
        static double[][] MiddleGapRows(){return DelayCases(true);}
        static double[][] DelayCases(bool middle){
            var corners=middle?JitterGapRows():null;
            var rows=new List<double[]>();
            foreach(var r in ReceiptGapRows()){
                int compatible=0;
                double earliest=double.PositiveInfinity,latest=double.NegativeInfinity;
                double minimum=double.PositiveInfinity,maximum=0;
                bool contact=false;
                int radix=middle?3:2,unit=middle?1:2;
                for(int lags=0;lags<radix*radix*radix;lags++){
                    double a=unit*(lags%radix),b=unit*(lags/radix%radix),c=unit*(lags/(radix*radix));
                    double h=(r[6]+b-a)/1000,k=(r[7]+c-b)/1000;
                    double t=h+k,scale=t*h*k/2,d=r[8],step=r[2],u=r[4],w=r[3];
                    double low=Math.Max(Math.Max(0,r[5]-step/2),(t*(u-step/2)-h*(w+step/2)+scale*(d-400))/k);
                    double high=Math.Min(r[5]+step/2,(t*(u+step/2)-h*(w-step/2)+scale*(d+400))/k);
                    if(low>high)continue;
                    compatible|=1<<lags;
                    double v=GapSpeed(high,u,w,step,h,k,d,true),z=GapSpeed(low,u,w,step,h,k,d,false);
                    double age=r[13]+a;
                    if(v>z+1e-7||v-(d+400)*.0205<=0||v+Math.Min(0,t*(d-400))<=0)
                        throw new Exception("Jitter speed");
                    double slow=Math.Sqrt(v*v-2*(d+400)*high),fast=Math.Sqrt(z*z-2*(d-400)*low);
                    if(!(slow>0&&fast>0))throw new Exception("Jitter root");
                    contact|=low==0;
                    earliest=Math.Min(earliest,2000*low/(z+fast)-age-r[14]);
                    latest=Math.Max(latest,2000*high/(v+slow)-age+r[14]);
                    minimum=Math.Min(minimum,slow);maximum=Math.Max(maximum,fast);
                }
                // The two constant delay histories must still be possible.
                int required=middle?1|(1<<13)|(1<<26):129;
                if((compatible&required)!=required)throw new Exception("Missing constant latency");
                int kind=contact?0:latest<=0?1:earliest<=0?2:latest<=10?3:earliest>10?4:5;
                var record=new[]{r[0],r[1],r[2],r[3],r[4],r[5],r[6],r[7],r[8],r[13],r[14],
                    compatible,r[18],kind,earliest,latest,minimum,maximum};
                if(middle){
                    var original=corners[rows.Count];record[12]=original[13];
                    Array.Resize(ref record,22);
                    Array.Copy(original,14,record,18,4);
                }
                rows.Add(record);
            }
            return rows.ToArray();
        }
        // Cover every delay in [0,2] ms. A box can include velocities
        // requiring inconsistent histories, so its extrema are outer
        // bounds. Use the discrete cases separately as inner witnesses.
        static double[][] DelayBoxRows(){
            var rows=MiddleGapRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];Array.Resize(ref r,26);
                double x=Math.Max(0,r[5]-r[2]/2),y=r[5]+r[2]/2;
                double fast=r[8]-400,slow=r[8]+400;
                double first=double.PositiveInfinity,last=double.NegativeInfinity;
                double minimum=double.PositiveInfinity,maximum=0;
                for(int cell=0;cell<8;cell++){
                    double a=.25*cell,b=a+.25;
                    double lower=0,upper=double.PositiveInfinity;
                    for(int j=0;j<2;j++){
                        double duration=r[6]+j*r[7];
                        double h=(duration-b)*.001,k=(duration+2-a)*.001;
                        double near=r[4-j]-r[2]/2-y,far=r[4-j]+r[2]/2-x;
                        if(near<=0||h<=0)throw new Exception("History sign");
                        // Bound the quotient and the slowing term separately.
                        lower=Math.Max(lower,near/k-.5*Math.Max(slow*h,slow*k));
                        upper=Math.Min(upper,far/h-.5*Math.Min(fast*h,fast*k));
                    }
                    if(lower>upper)continue;
                    double v=Math.Sqrt(lower*lower-2*slow*y),z=Math.Sqrt(upper*upper-2*fast*x);
                    if(!(v>0&&z>0&&lower-Math.Max(0,slow)*.0205>0))
                        throw new Exception("No monotone crossing");
                    first=Math.Min(first,2000*x/(upper+z)-r[9]-b-r[10]);
                    last=Math.Max(last,2000*y/(lower+v)-r[9]-a+r[10]);
                    minimum=Math.Min(minimum,Math.Sqrt(lower*lower-2*slow*(slow>=0?y:x)));
                    maximum=Math.Max(maximum,Math.Sqrt(upper*upper-2*fast*(fast>=0?x:y)));
                }
                if(first>last)throw new Exception("Empty age range");
                r[12]=r[13];r[13]=x==0?0:last<=0?1:first<=0?2:last<=10?3:first>10?4:5;
                Array.Copy(r,14,r,18,4);
                r[14]=first;r[15]=last;r[16]=minimum;r[17]=maximum;
                r[22]=8;r[23]=2;r[24]=first-r[18];r[25]=last-r[19];
                rows[i]=r;
            }
            return rows;
        }
        static double[][] ClosingWorkRows(){
            var rows=new List<double[]>();
            foreach(var r in DelayBoxRows()){
                if(r[13]!=3)continue;
                var a=HeatWaterBalance.ClosingWork.At(r[16],1000,.25,2);
                var b=HeatWaterBalance.ClosingWork.At(r[17],1000,.25,2);
                rows.Add(new[]{r[0],r[1],r[2],r[3],r[4],r[5],r[6],r[7],r[8],r[9],
                    r[14],r[15],r[16],r[17],a.EnergyJ,b.EnergyJ,a.HeatJ,b.HeatJ,
                    a.OtherJ,b.OtherJ,a.CoolingEquivalentMg,b.CoolingEquivalentMg});
            }
            return rows.ToArray();
        }
        static double[][] SupportWorkRows(){
            var rows=new List<double[]>();var upcoming=ClosingWorkRows();
            foreach(double u in new[]{-.3,-.15,0,.15})for(int i=0;i<upcoming.Length;i++){
                var r=upcoming[i];
                var w=HeatWaterBalance.MovingSupportWork.Range(r[12],r[13],u,1000,.25,2);
                rows.Add(new[]{i+1.0,u,r[12]/1000,r[13]/1000,w.LowSupplyJ,w.HighSupplyJ,
                    w.MinDeltaJ,w.MaxDeltaJ,w.PeakSpeed,w.Low.EnergyJ,w.High.EnergyJ,
                    w.Low.HeatJ,w.High.HeatJ,w.Low.CoolingEquivalentMg,w.High.CoolingEquivalentMg});
            }
            return rows.ToArray();
        }
        static double[][] FreeCaptureRows(){
            var rows=new List<double[]>();var upcoming=ClosingWorkRows();
            foreach(double u in new[]{-.30,-.15})foreach(double ratio in new[]{.5,1,4}){
                double peak=HeatWaterBalance.FreeCapture.PeakSpeed(u,ratio);
                for(int i=0;i<upcoming.Length;i++){
                    var r=upcoming[i];double lo=r[12]/1000,hi=r[13]/1000;
                    var a=HeatWaterBalance.FreeCapture.At(lo,u,ratio,.25,2);
                    var b=HeatWaterBalance.FreeCapture.At(hi,u,ratio,.25,2);
                    double top=Math.Min(hi,Math.Max(lo,peak));
                    var c=HeatWaterBalance.FreeCapture.At(top,u,ratio,.25,2);
                    rows.Add(new[]{i+1.0,ratio,u,lo,hi,a.FinalMps,b.FinalMps,a.BodyJ,b.BodyJ,
                        a.SupportJ,b.SupportJ,Math.Min(a.BodyJ,b.BodyJ),c.BodyJ,top,
                        a.Dissipation.EnergyJ,b.Dissipation.EnergyJ,a.Dissipation.HeatJ,b.Dissipation.HeatJ,
                        a.Dissipation.CoolingEquivalentMg,b.Dissipation.CoolingEquivalentMg});
                }
            }
            return rows.ToArray();
        }
        static double[][] ReboundRows(){
            var rows=new List<double[]>();var upcoming=ClosingWorkRows();
            foreach(double u in new[]{-.30,-.15})foreach(double e in new[]{0,.25,.5,1}){
                double peak=HeatWaterBalance.FreeCapture.ImpactPeak(u,1,e);
                for(int i=0;i<upcoming.Length;i++){
                    var r=upcoming[i];double lo=r[12]/1000,hi=r[13]/1000;
                    var a=HeatWaterBalance.FreeCapture.Impact(lo,u,1,e,.25,2);
                    var b=HeatWaterBalance.FreeCapture.Impact(hi,u,1,e,.25,2);
                    double top=Math.Min(hi,Math.Max(lo,peak));
                    var c=HeatWaterBalance.FreeCapture.Impact(top,u,1,e,.25,2);
                    rows.Add(new[]{i+1.0,e,u,lo,hi,a.FinalMps,b.FinalMps,a.SupportFinalMps,b.SupportFinalMps,
                        a.BodyJ,b.BodyJ,a.SupportJ,b.SupportJ,Math.Min(a.BodyJ,b.BodyJ),c.BodyJ,top,
                        a.Dissipation.EnergyJ,b.Dissipation.EnergyJ,a.Dissipation.HeatJ,b.Dissipation.HeatJ,
                        a.Dissipation.CoolingEquivalentMg,b.Dissipation.CoolingEquivalentMg});
                }
            }
            return rows.ToArray();
        }
        static double[][] PulseRows(){
            var rows=new List<double[]>();var upcoming=ClosingWorkRows();
            foreach(double e in new[]{0,.5,1})foreach(double ms in new[]{8,16,32}){
                for(int i=0;i<upcoming.Length;i++){
                    var r=upcoming[i];double lo=r[12]/1000,hi=r[13]/1000;
                    var a=HeatWaterBalance.FreeCapture.Impact(lo,-.15,1,e,.25,2);
                    var b=HeatWaterBalance.FreeCapture.Impact(hi,-.15,1,e,.25,2);
                    rows.Add(new[]{i+1.0,e,ms,lo,hi,a.ImpulsePerKg,b.ImpulsePerKg,
                        a.PeakLoad(ms/1000),b.PeakLoad(ms/1000),a.Dissipation.HeatJ,b.Dissipation.HeatJ,
                        a.Dissipation.CoolingEquivalentMg,b.Dissipation.CoolingEquivalentMg});
                }
            }
            return rows.ToArray();
        }
        // Three pads on a single digit receive the same normalized
        // signal. Synthetic full scale 40 N/kg. No load in the other foot.
        static double[][] PadPulseRows(){
            var rows=new List<double[]>();
            var impact=HeatWaterBalance.FreeCapture.Impact(.3,-.15,1,0,.25,2);
            foreach(int ms in new[]{8,16,32}){
                var pad=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
                pad.Observe(0,input);
                for(int t=1;t<=128;t++){
                    double load=impact.MeanLoad(ms*.001,(t-1)*.001,t*.001);
                    input[0]=input[1]=input[2]=load/40;
                    pad.Observe(t*.001,input);
                    rows.Add(new[]{(double)ms,t,load,pad.Strain(0),pad.Pulses(0,0),pad.Pulses(0,1),
                        pad.Pulses(0,2),pad.Pulses(1,0),pad.Pulses(1,1),pad.Pulses(1,2)});
                }
            }
            return rows.ToArray();
        }
        // Only evaluate the two reported bounds. The relay has a
        // threshold and the time of its first pulse need not be continuous.
        static double[][] EntryPulseRows(){
            var rows=new List<double[]>();var work=ClosingWorkRows();
            foreach(int ms in new[]{8,16,32}){
                var seen=new Dictionary<double,double[]>();
                for(int i=0;i<work.Length;i++)for(int edge=0;edge<2;edge++){
                    double speed=work[i][12+edge]/1000;
                    double[] sample;
                    if(!seen.TryGetValue(speed,out sample)){
                        var hit=HeatWaterBalance.FreeCapture.Impact(speed,-.15,1,0,.25,2);
                        var pad=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
                        pad.Observe(0,input);double peak=0;
                        for(int t=1;t<=128;t++){
                            double load=hit.MeanLoad(ms*.001,(t-1)*.001,t*.001);
                            if(load>40)throw new Exception("Pad scale");
                            SetDigitLoad(input,0,0,load/40);pad.Observe(t*.001,input);
                            peak=Math.Max(peak,pad.Strain(0));
                        }
                        int first=0;
                        for(int t=1;t<=128;t++)if(pad.RisingFoot(t,0).RelayPulses>0){first=t;break;}
                        sample=new[]{speed,hit.ImpulsePerKg,hit.Dissipation.HeatJ,hit.Dissipation.CoolingEquivalentMg,
                            peak,pad.Pulses(0,1),first};
                        seen.Add(speed,sample);
                    }
                    rows.Add(new[]{i+1.0,edge,ms,sample[0],sample[1],sample[2],sample[3],
                        sample[4],sample[5],sample[6]});
                }
            }
            return rows.ToArray();
        }
        // Two independent half-mass examples, same total normal impulse.
        // Each stream has its own tissue and delayed afferent terminals.
        static double[][] TransitRows(){
            var rows=new List<double[]>();
            var hit=HeatWaterBalance.FreeCapture.Impact(.3,-.15,1,0,.25,2);
            foreach(int lead in new[]{0,1})foreach(int shift in new[]{0,1}){
                var pad=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
                for(int i=0;i<64;i++){
                    pad.Clear();Array.Clear(input,0,input.Length);
                    for(int t=0;t<=250;t+=125)pad.Observe(t*.001,input);
                    int duration=i%2==0?16:32;
                    int offset=shift==1&&i>=32?(i%2==0?-2:-12):0;
                    for(int t=251;t<=411;t++){
                        int a=t-270,b=a-offset;
                        SetDigitLoad(input,lead,0,a<=0?0:hit.MeanLoad(.008,(a-1)*.001,a*.001)/40);
                        SetDigitLoad(input,1-lead,0,b<=0?0:hit.MeanLoad(duration*.001,(b-1)*.001,b*.001)/40);
                        pad.Observe(t*.001,input);
                    }
                    var m=pad.Opposite;
                    if(m.Completed!=i+1||!m.LastTransit.HasValue||pad.RisingFoot(286,lead).RelayPulses!=1)
                        throw new Exception("Expected one opening");
                    var demand=HeatWaterBalance.ForecastDemand(pad,pad.Generation,286,1-lead).Value;
                    int pending=0;
                    for(int t=287;t<=289;t++)pending+=pad.RisingFoot(t,1-lead).Arrivals;
                    var loss=m.LastTransitTiming;
                    rows.Add(new[]{(double)lead,shift,i+1,duration,offset,m.LastTransit.Value,m.LastDelay,
                        pending,demand.Emitted,demand.Arrived,demand.Relayed,demand.Cost(1,2,.5),
                        loss.HasValue?loss.Value.Pooled:-1,loss.HasValue?loss.Value.ByLead:-1,
                        loss.HasValue?loss.Value.Recent:-1,m.TransitScored});
                }
            }
            return rows.ToArray();
        }
        static double PulseLevel(HeatWaterBalance.FreeCapture hit,int duration,int t,int width,bool point){
            if(point)return t<=0||t>=duration?0:hit.PeakLoad(.001*duration)*Math.Sin(Math.PI*t/duration);
            return hit.SampleLoad(.001*duration,.001*(t-width),.001*t);
        }
        // Repeat the cadence probe with the true interval mean and with
        // a packet of individual 1 ms means. No hidden onset is inferred.
        static double[][] DeliveryRows(){
            var rows=new List<double[]>();
            var hit=HeatWaterBalance.FreeCapture.Impact(.3,-.15,1,0,.25,2);
            foreach(int step in new[]{1,2,4,8,12,16,24,32})
            foreach(int duration in new[]{16,32})foreach(int offset in new[]{0,duration==16?-2:-12})
            foreach(int side in new[]{0,1})for(int phase=0;phase<step;phase++)for(int mode=0;mode<3;mode++){
                var pad=new PlantarAfferents();pad.Observe(0,new double[PlantarAfferents.Pads]);
                int width=mode==2?1:step,start=285+phase;
                var block=new double[step/width][];
                for(int i=0;i<block.Length;i++)block[i]=new double[PlantarAfferents.Pads];
                double shortSum=0,otherSum=0;
                for(int t=step;t<=492;t+=step){
                    for(int i=0;i<block.Length;i++){
                        int k=t-step+(i+1)*width-start;
                        double a=PulseLevel(hit,8,k,width,mode==0);
                        double b=PulseLevel(hit,duration,k-offset,width,mode==0);
                        shortSum+=a*width*.001;otherSum+=b*width*.001;
                        SetDigitLoad(block[i],side,0,a/40);
                        SetDigitLoad(block[i],1-side,0,b/40);
                    }
                    if(mode==0)pad.Observe(.001*t,block[0]);
                    else if(!pad.ObserveBins(pad.Generation,t-step,width,block))throw new Exception("Delivery");
                }
                var m=pad.Opposite;var timing=pad.SamplingAt(pad.ElapsedMs*.001).Value;
                int emitted=0,arrived=0,relayed=0;
                for(long tick=pad.ElapsedMs-249;tick<=pad.ElapsedMs;tick++){
                    var r=pad.RisingTick(tick);emitted+=r.Emitted;arrived+=r.Arrivals;relayed+=r.RelayPulses;
                }
                rows.Add(new[]{(double)step,phase,side,duration,offset,mode,shortSum,otherSum,
                    m.Completed,m.Bilateral,m.LastTransit??-1,m.LastDelay,emitted,arrived,relayed,
                    emitted+2*arrived+.5*relayed,timing.WidestMs,timing.BetweenPoints,timing.FromMeans});
            }
            return rows.ToArray();
        }
        // Identical 1 ms means. Vary only the packet boundaries.
        // Shift the opening by one ms after each set of four contacts.
        static double[][] ReceiptRows(){
            var rows=new List<double[]>();
            var hit=HeatWaterBalance.FreeCapture.Impact(.3,-.15,1,0,.25,2);
            foreach(int step in new[]{1,4,8,16,32})foreach(int lead in new[]{0,1}){
                var pad=new PlantarAfferents();
                var packet=new double[step][];
                for(int j=0;j<step;j++)packet[j]=new double[PlantarAfferents.Pads];
                for(int i=0;i<128;i++){
                    int start=270+i/4,opening=start+16;
                    int duration=i%2==0?16:32;
                    int offset=i%4<2?0:duration==16?-2:-12;
                    pad.Clear();pad.Observe(0,new double[PlantarAfferents.Pads]);
                    for(int t=0;t<480;t+=step){
                        for(int j=0;j<step;j++){
                            int k=t+j+1-start;
                            SetDigitLoad(packet[j],lead,0,PulseLevel(hit,8,k,1,false)/40);
                            SetDigitLoad(packet[j],1-lead,0,PulseLevel(hit,duration,k-offset,1,false)/40);
                        }
                        if(!pad.ObserveBins(pad.Generation,t,1,packet))throw new Exception("Sequence");
                    }
                    var m=pad.Opposite;var r=m.LastReceipt.Value;
                    var full=HeatWaterBalance.ForecastDemand(pad,pad.Generation,opening,1-lead).Value;
                    var rest=HeatWaterBalance.RemainingDemand(pad,pad.Generation,opening,1-lead,r.Elapsed).Value;
                    rows.Add(new[]{(double)step,lead,i+1,opening,duration,offset,m.LastTransit.Value,m.LastDelay,
                        r.Elapsed,r.AlreadySeen?1:0,r.Prior,r.Scored?r.Surviving:-1,
                        r.Scored?r.Original:-1,r.Scored?r.Conditional:-1,m.FutureScored,m.AlreadySeen,
                        full.Cost(1,2,.5),rest.Cost(1,2,.5),rest.CarriedIn,rest.Emitted,rest.Arrived,rest.Relayed});
                }
            }
            return rows.ToArray();
        }
        // Save each estimate before supplying the following pressure
        // samples. Compare to the measured outcome only after completion.
        static double[][] UpcomingRows(){return ReadOutlooks(false);}
        static double[][] CommittedRows(){return ReadOutlooks(true);}
        static double[][] ReadOutlooks(bool includePrefix){
            var rows=new List<double[]>();
            var hit=HeatWaterBalance.FreeCapture.Impact(.3,-.15,1,0,.25,2);
            int[] ages={0,4,6,8,19,20,124};
            foreach(int lead in new[]{0,1}){
                var pad=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
                for(int i=0;i<128;i++){
                    pad.Clear();Array.Clear(input,0,input.Length);
                    for(int t=0;t<=250;t+=125)pad.Observe(t*.001,input);
                    int kind=i%8;
                    int duration=new[]{16,32,16,32,0,16,32,16}[kind];
                    int offset=new[]{0,0,-2,-12,0,0,0,-2}[kind];
                    int j=0;
                    var saved=new ToeSequence.AcrossFeet.Outlook?[ages.Length];
                    var projected=new PlantarAfferents.RelayOutlook?[ages.Length];
                    var due=new int[ages.Length];
                    for(int t=251;t<=411;t++){
                        int k=t-270;
                        SetDigitLoad(input,lead,0,PulseLevel(hit,8,k,1,false)/40);
                        SetDigitLoad(input,1-lead,0,duration==0?0:PulseLevel(hit,duration,k-offset,1,false)/40);
                        pad.Observe(t*.001,input);
                        if(j>=ages.Length||t!=286+ages[j])continue;
                        saved[j]=pad.Opposite.Upcoming();
                        if(includePrefix)projected[j]=pad.ProjectUpcoming();
                        due[j]=pad.DueFromQueue(1-lead,125-ages[j]).Value;
                        j++;
                    }
                    var m=pad.Opposite;
                    if(m.Completed!=i+1||j!=ages.Length||m.Upcoming().HasValue)throw new Exception("Open clock");
                    for(j=0;j<ages.Length;j++){
                        var r=saved[j];int age=ages[j];
                        if(r.HasValue!=(m.LastDelay==0||m.LastDelay>age)||
                            (r.HasValue&&(r.Value.Elapsed!=age||r.Value.Foot!=1-lead)))throw new Exception("Early result");
                        var cost=HeatWaterBalance.RemainingDemand(pad,pad.Generation,286,1-lead,age).Value;
                        if(due[j]!=cost.CarriedIn)throw new Exception("Arrival mismatch");
                        if(includePrefix){
                            var copy=projected[j];
                            if(r.HasValue!=copy.HasValue)throw new Exception("Detached state");
                            var q=copy.GetValueOrDefault();var z=q.Prefix;
                            var bill=HeatWaterBalance.CommittedDemand(z);
                            if(r.HasValue){
                                int relays=0,first=0;
                                for(int dt=1;dt<=r.Value.NearMs;dt++)for(int c=0;c<3;c++){
                                    var w=pad.RawFoot(286+age+dt,1-lead,c);
                                    relays+=w.RelayPulses;
                                    if(c==1&&first==0&&w.RelayPulses!=0)first=dt;
                                }
                                if(z.Length!=r.Value.NearMs||z.FirstMs!=first||z.FirstDigits!=(first==0?0:1)||
                                    bill.Arrived!=due[j]||bill.Relayed!=relays||bill.Emitted!=0||
                                    bill.Cost(1,2,.5)>cost.Cost(1,2,.5))throw new Exception("Prefix cost");
                            }
                            rows.Add(new[]{(double)lead,i+1,age,m.LastTransit.Value,m.LastDelay,
                                r.HasValue?r.Value.Support:-1,r.HasValue?r.Value.ByEnd??-1:-1,
                                copy.HasValue?z.Length:-1,copy.HasValue?z.FirstMs:-1,q.LaterSupport??-1,q.ByEnd??-1,
                                copy.HasValue?bill.Arrived:-1,copy.HasValue?bill.Relayed:-1,
                                copy.HasValue?bill.Cost(1,2,.5):-1,cost.Cost(1,2,.5)});
                            continue;
                        }
                        rows.Add(new[]{(double)lead,i+1,age,m.LastTransit.Value,m.LastDelay,
                            r.HasValue?r.Value.Support:-1,r.HasValue?r.Value.NearMs:-1,
                            r.HasValue?r.Value.Near??-1:-1,r.HasValue?r.Value.ByEnd??-1:-1,
                            due[j],cost.CarriedIn,cost.Cost(1,2,.5)});
                    }
                }
            }
            return rows.ToArray();
        }
        // A common read time, fixed before examining any of the pulses.
        // Bounds get no part of the future pressure waveform.
        static double[][] FourthRows(){
            var rows=new List<double[]>();
            var seen=new Dictionary<Tuple<int,double>,double[]>();
            foreach(var r in EntryPulseRows()){
                int ms=(int)r[2];double speed=r[3];
                var key=Tuple.Create(ms,speed);
                double[] x;
                if(!seen.TryGetValue(key,out x)){
                    var hit=HeatWaterBalance.FreeCapture.Impact(speed,-.15,1,0,.25,2);
                    var p=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
                    p.Observe(0,input);
                    PlantarAfferents.FourthRange edge=default(PlantarAfferents.FourthRange);
                    for(int t=1;t<=20;t++){
                        SetDigitLoad(input,0,0,PulseLevel(hit,ms,t,1,false)/40);
                        p.Observe(t*.001,input);
                        if(t==16)edge=p.FourthStep(0).Value;
                    }
                    var low=HeatWaterBalance.FourthDemand(edge,false);
                    var high=HeatWaterBalance.FourthDemand(edge,true);
                    int emissions=0,arrivals=0,pulses=0;
                    for(int c=0;c<3;c++){
                        emissions+=p.RawFoot(17,0,c).Emitted;
                        arrivals+=p.RawFoot(20,0,c).Arrivals;
                        pulses+=p.RawFoot(20,0,c).RelayPulses;
                    }
                    int rise=p.RisingFoot(20,0).RelayPulses;
                    if(emissions!=arrivals||emissions<low.Emitted||emissions>high.Emitted||
                        pulses<low.Relayed||pulses>high.Relayed||rise<edge.RequiredRising||
                        rise>edge.PossibleRising)throw new Exception("Fourth step outside limits");
                    x=new[]{(double)edge.RequiredRising,edge.PossibleRising,rise,low.Emitted,high.Emitted,emissions,
                        low.Relayed,high.Relayed,pulses,low.Cost(1,2,.5),high.Cost(1,2,.5),3*emissions+.5*pulses};
                    seen.Add(key,x);
                }
                rows.Add(new[]{r[0],r[1],r[2],r[3],r[5],r[6],r[9],
                    x[0],x[1],x[2],x[3],x[4],x[5],x[6],x[7],x[8],x[9],x[10],x[11]});
            }
            return rows.ToArray();
        }
        // The two speed limits share one approach. Keep the mechanical
        // heat separate from the model of the pressure signals it evokes.
        static double[][] RecoveryCostRows(){
            var rows=new List<double[]>();
            var seen=new Dictionary<Tuple<int,double>,double[]>();
            foreach(var r in EntryPulseRows()){
                int ms=(int)r[2];double speed=r[3];
                var key=Tuple.Create(ms,speed);
                double[] x;
                if(!seen.TryGetValue(key,out x)){
                    var hit=HeatWaterBalance.FreeCapture.Impact(speed,-.15,1,0,.25,2);
                    var p=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
                    var series=BreathingFeet(p,40);p.Observe(0,input);
                    double early=0;
                    HeatWaterBalance.FootBalance first=null;
                    var stop=default(HeatWaterBalance.OutstandingCost);
                    for(int t=1;t<=128;t++){
                        SetDigitLoad(input,0,0,PulseLevel(hit,ms,t,1,false)/40);
                        p.Observe(t*.001,input);
                        if(t==20){
                            first=series.Read(.020);stop=series.Outstanding(.020,2).Value;
                            var u=first.Signals;
                            early=u.Emissions+2*u.Arrivals+.5*u.Relays;
                        }
                    }
                    var b=series.Read(.128);var a=b.Body;var g=b.Signals;
                    var later=series.Outstanding(.128,2).Value;
                    x=new[]{early,(double)g.Emissions,g.Arrivals,g.Relays,
                        g.Emissions+2*g.Arrivals+.5*g.Relays,a.UnreplenishedJ,b.PendingBreathMg,
                        a.MetabolicJ.Value-.256,a.StoredJ.Value-.096,a.WaterChangeMg.Value,
                        later.InputJ,later.ProducedMg,later.EvaporatedMg,later.HeatJ,later.WaterMg,
                        first.Body.UnreplenishedJ,first.PendingBreathMg,stop.InputJ,stop.HeatJ,stop.WaterMg};
                    seen.Add(key,x);
                }
                rows.Add(new[]{r[0],r[1],r[2],speed,r[5],r[6],x[0],x[1],x[2],x[3],x[4],x[5],
                    x[6],x[7],x[8],x[9],x[10],x[11],x[12],x[13],x[14],x[15],x[16],x[17],x[18],x[19]});
            }
            return rows.ToArray();
        }
        static void RecoveryCostChecks(){
            var stock=new HeatWaterBalance.SensoryReserve(1,1,.75);
            var lag=new HeatWaterBalance.RespiratoryLag(.1875,40);
            var left=HeatWaterBalance.OutstandingCost.From(3*ReserveUnit,.00003,stock,lag,4,.5,2).Value;
            Check(Near(left.InputJ,4*ReserveUnit)&&Near(left.HeatJ,-.0001820703125)&&
                Near(left.WaterMg,-.00009103515625),"Önceden harcanan enerji ikinci kez ısı sayılmıyor");
            var idle=new HeatWaterBalance.SensoryReserve(1,0,.75);
            var pending=HeatWaterBalance.OutstandingCost.From(0,.01,idle,lag,4,.5,2).Value;
            Check(!HeatWaterBalance.OutstandingCost.From(.1,0,idle,lag,4,.5,2).HasValue&&
                Near(pending.HeatJ,-.02)&&Near(pending.WaterMg,-.01)&&pending.InputJ==0,
                "Dolum yoksa enerji borcu açık kalıyor, borç sıfırken de solunum kaybı sürebiliyor");
            bool invalid=false;
            try{HeatWaterBalance.OutstandingCost.From(.1,0,stock,lag,4,.5,double.NaN);}
            catch(ArgumentOutOfRangeException){invalid=true;}
            Check(invalid&&!HeatWaterBalance.OutstandingCost.From(.1,.01,stock,null,4,.5,2).HasValue,
                "Bilinmeyen solunum ve geçersiz buharlaşma katsayısı kayıp yokmuş gibi işlenmiyor");
            int verified=0;
            foreach(double tau in new[]{0.0,40.0})foreach(int foot in new[]{0,1}){
                var p=new PlantarAfferents();double[] load=new double[PlantarAfferents.Pads];
                var series=BreathingFeet(p,tau);
                if(series.Outstanding(0,2).HasValue)throw new Exception("Unobserved");
                p.Observe(0,load);
                for(int t=1;t<=64;t++){
                    SetDigitLoad(load,foot,0,t<=32?.6:.1);
                    SetDigitLoad(load,1-foot,1,t<=28?.1:.3);
                    p.Observe(t*.001,load);
                }
                var b=series.Read(.064);var end=series.Outstanding(.064,2).Value;
                var after=series.ProjectQuiet(.064,2000,false);
                if(b!=series.Read(.064)||b.LeftDebtJ<=0||b.RightDebtJ<=0||
                    !Near(after.Body.UnreplenishedJ,0)||!Near(after.PendingBreathMg,0)||
                    !Near(after.Body.MetabolicJ.Value-b.Body.MetabolicJ.Value-4,end.InputJ)||
                    !Near(after.Body.StoredJ.Value-b.Body.StoredJ.Value-1.5,end.HeatJ)||
                    !Near(after.Body.WaterChangeMg.Value-b.Body.WaterChangeMg.Value,end.WaterMg))
                    throw new Exception("Settled response");
                verified++;
            }
            Check(verified==4,"İki ayakta kalan maliyet, ani ve gecikmeli solunumda adım adım geri ödeme hesabıyla uyuşuyor");
            var rows=RecoveryCostRows();int debt=0,tail=0;
            foreach(var r in rows){
                double input=r[10]*ReserveUnit/.75;
                if(!Near(r[13]+r[16],input)||!Near(r[14]+r[19],input*.625)||
                    !Near(r[15]+r[20],-input*.0625)||r[6]>r[10])throw new Exception("Cost closure");
                if(!Near(r[23]*.75,r[21])||!Near(r[24],r[23]*.625-r[21]-2*r[22])||
                    !Near(r[25],-r[23]*.0625-r[22]))throw new Exception("Early cost");
                if(r[21]>0)debt++;
                if(r[11]==0&&r[12]>0)tail++;
            }
            Check(rows.Length==28620&&debt>0&&tail==20520,
                "Hareketli dalda basınç sinyallerinin enerji, ısı ve su hesapları iki hız sınırında da kapanıyor");
        }
        static double[] ContactShape(HeatWaterBalance.YieldingContact contact,bool symmetric,bool trace=false,
            double delayMs=0,bool coupled=false){
            var p=new PlantarAfferents(coupled);var input=new double[PlantarAfferents.Pads];
            var series=BreathingFeet(p,40);p.Observe(0,input);
            int first=0,emission=0,arrival=0;double impulse=0,after=0;
            if(!(delayMs>=0&&delayMs<1)||symmetric&&delayMs!=0)throw new ArgumentOutOfRangeException("delayMs");
            double onset=delayMs*.001;
            var bin=new[]{input};
            for(int t=1;t<=128;t++){
                double a=(t-1)*.001,b=t*.001;
                double force=symmetric?contact.Impact.MeanLoad(contact.Duration,a,b):contact.SampleLoad(a-onset,b-onset);
                if(force<0||force>40||force>contact.Peak+1e-12)throw new Exception("Pad load");
                impulse+=force*(b-a);
                SetDigitLoad(input,0,0,force/40);
                if(!p.ObserveBins(p.Generation,t-1,1,bin))throw new Exception("Pressure bin");
                var rise=p.RisingFoot(t,0);
                if(emission==0&&rise.Emitted>0)emission=t;
                if(arrival==0&&rise.Arrivals>0)arrival=t;
                if(first==0&&rise.RelayPulses>0)first=t;
                // The event belongs to the end of the sensor tick. Do
                // not move it to the centre of its pressure interval.
                if(trace&&(t-delayMs)*.001>=contact.Duration)for(int ch=0;ch<3;ch++){
                    var w=p.RawFoot(t,0,ch);
                    after+=w.Emitted+2*w.Arrivals+.5*w.RelayPulses;
                }
            }
            if(!Near(impulse,contact.Impact.ImpulsePerKg))throw new Exception("Lost impulse");
            var snapshot=series.Read(.128);
            var events=snapshot.Signals;
            double cost=events.Emissions+2*events.Arrivals+.5*events.Relays;
            var extra=series.Outstanding(.128,2).Value;
            double heat=snapshot.Body.StoredJ.Value-.096+extra.HeatJ;
            double water=snapshot.Body.WaterChangeMg.Value+extra.WaterMg;
            if(!Near(heat,cost*ReserveUnit/.75*.625)||!Near(water,-cost*ReserveUnit/.75*.0625))
                throw new Exception("Signal balance");
            if(trace){
                var support=p.SupportAt(.128,128).Value;
                if(support.AllRelays!=events.Relays||support.Rising!=support.Means||
                    support.CostWithoutPressure>cost)throw new Exception("Relay mask");
                if(symmetric)throw new Exception("Different force profile");
                var a=contact.At(emission==0?0:(emission-delayMs)*.001);
                var b=contact.At(arrival==0?0:(arrival-delayMs)*.001);
                var c=contact.At(first==0?0:(first-delayMs)*.001);
                return new[]{1000*contact.Duration,emission,arrival,first,
                    a.ForcePerKg,b.ForcePerKg,c.ForcePerKg,c.BodyM*1000,c.SupportM*1000,
                    c.BodyMps,c.SupportMps,c.DeflectionM*1000,c.ClearanceM*1000,
                    cost,after,heat,water,snapshot.PendingBreathMg,
                      support.Rising,support.WithoutPressure,support.AllRelays,support.AllWithoutPressure};
            }
            return new[]{(double)first,cost,snapshot.PendingBreathMg,heat,water};
        }
        // Both profiles receive exactly the same impulse, peak and
        // duration. Their timing differs except in the elastic control.
        static double[][] YieldingRows(){return ContactRows(false);}
        static double[][] SignalTimeRows(){return ContactRows(true);}
        static double[][] ContactPhaseRows(){return ContactRows(true,true);}
        // Hold the collision fixed. Only the offset of first touch relative
        // to the sampling clock changes. The eight offsets are a grid, not
        // a probability distribution or bounds on all continuous phases.
        static double[] ContactPhases(HeatWaterBalance.YieldingContact contact){
            int loaded=0,edge=0,apart=0,quiet=0;
            double first=129,last=0,largestGap=0,minCost=double.MaxValue,maxCost=0;
            double minHeat=double.MaxValue,maxHeat=0,minWater=0,maxWater=double.MinValue;
            for(int j=0;j<8;j++){
                double delay=j*.125;
                var r=ContactShape(contact,false,true,delay);
                minCost=Math.Min(minCost,r[13]);maxCost=Math.Max(maxCost,r[13]);
                minHeat=Math.Min(minHeat,r[15]);maxHeat=Math.Max(maxHeat,r[15]);
                minWater=Math.Min(minWater,r[16]);maxWater=Math.Max(maxWater,r[16]);
                if(r[3]==0){quiet++;continue;}
                double ms=r[3]-delay;
                first=Math.Min(first,ms);last=Math.Max(last,ms);
                largestGap=Math.Max(largestGap,r[12]);
                if(ms<r[0]){loaded++;if(r[6]<=0||r[12]!=0)throw new Exception("Unloaded");}
                else if(ms==r[0]){edge++;if(r[6]!=0||r[12]!=0)throw new Exception("Release");}
                else{apart++;if(r[6]!=0||r[12]<=0)throw new Exception("Gap");}
            }
            return new[]{1000*contact.Duration,loaded,edge,apart,quiet,last==0?0:first,last,
                largestGap,minCost,maxCost,minHeat,maxHeat,minWater,maxWater};
        }
        static double[][] TissueLagRows(){return ContactRows(true,false,true);}
        static double[] TissueComparisons(HeatWaterBalance.YieldingContact contact){
            int earlier=0,later=0,added=0,lost=0,both=0,neither=0,loadedA=0,loadedB=0;
            double costA=0,costB=0,heatA=0,heatB=0,waterA=0,waterB=0;
            int up=0,down=0;
            for(int j=0;j<8;j++){
                double delay=j*.125;
                var a=ContactShape(contact,false,true,delay);
                var b=ContactShape(contact,false,true,delay,true);
                if(a[3]>0&&a[3]-delay<a[0])loadedA++;
                if(b[3]>0&&b[3]-delay<b[0])loadedB++;
                if(a[3]>0&&b[3]>0){
                    both++;
                    if(a[3]<b[3])later++;
                    if(a[3]>b[3])earlier++;
                }else if(a[3]>0)lost++;
                else if(b[3]>0)added++;
                else neither++;
                if(b[13]>a[13])up++;
                if(b[13]<a[13])down++;
                costA+=a[13];costB+=b[13];heatA+=a[15];heatB+=b[15];waterA+=a[16];waterB+=b[16];
            }
            return new[]{1000*contact.Duration,both,neither,added,lost,earlier,later,loadedA,loadedB,
                up,down,costA/8,costB/8,heatA/8,heatB/8,waterA/8,waterB/8};
        }
        static double[][] RelaySupportRows(){return ContactRows(true,false,false,true);}
        static double[] SupportPhases(HeatWaterBalance.YieldingContact contact){
            var x=new double[11];
            x[0]=1000*contact.Duration;
            for(int j=0;j<8;j++){
                double delay=j*.125;
                var r=ContactShape(contact,false,true,delay,true);
                for(int i=1;i<=4;i++)x[i]+=r[17+i];
                if(r[3]>0){
                    double t=r[3]-delay;
                    if(t<r[0])x[5]++;
                    else if(t-1<r[0])x[6]++;
                    else x[7]++;
                }
                x[8]+=r[13];x[9]+=r[15];x[10]+=r[16];
            }
            return x;
        }
        static double[][] ContactRows(bool trace,bool phases=false,bool coupled=false,bool support=false){
            var rows=new List<double[]>();var work=ClosingWorkRows();
            foreach(double e in new[]{.25,.5,1.0}){
                var seen=new Dictionary<double,double[]>();
                for(int i=0;i<work.Length;i++)for(int edge=0;edge<2;edge++){
                    double speed=work[i][12+edge]/1000;
                    double[] x;
                    if(!seen.TryGetValue(speed,out x)){
                        var c=new HeatWaterBalance.YieldingContact(speed,-.15,1,e,.01025,.25,2);
                        if(support)x=SupportPhases(c);
                        else if(coupled)x=TissueComparisons(c);
                        else if(phases)x=ContactPhases(c);
                        else if(trace)x=ContactShape(c,false,true);
                        else{
                            var a=ContactShape(c,true);var b=ContactShape(c,false);
                            x=new[]{1000*c.Duration,1000*c.Centroid,c.Peak,c.Impact.ImpulsePerKg,
                                1000*c.MaxDeflection,1000*c.Residual,c.Impact.Dissipation.HeatJ,
                                c.Impact.Dissipation.CoolingEquivalentMg,a[0],b[0],a[1],b[1],
                                a[2],b[2],a[3],b[3],a[4],b[4]};
                        }
                        seen.Add(speed,x);
                    }
                    int length=trace&&!support&&!coupled&&!phases?18:x.Length;
                    var row=new double[length+4];
                    row[0]=i+1;row[1]=edge;row[2]=e;row[3]=speed;
                    Array.Copy(x,0,row,4,length);rows.Add(row);
                }
            }
            return rows.ToArray();
        }
        // A fresh tissue state per impact. Within an order, only completed
        // signal costs carry over. One instance of each speed and restitution.
        static double[][] BurstDemandRows(){
            var speeds=ClosingWorkRows().SelectMany(r=>new[]{r[12]/1000,r[13]/1000})
                .Distinct().OrderBy(v=>v).ToArray();
            var rows=new List<double[]>();
            double[] recovery={.25,.5,1};
            int n=3*speeds.Length;
            for(int j=0;j<8;j++)for(int reverse=0;reverse<2;reverse++){
                var pads=new PlantarAfferents(true);var memory=pads.Bursts(0);
                double delay=j*.125;
                for(int i=0;i<n;i++){
                    int k=reverse==0?i:n-1-i;
                    double speed=speeds[k/3],e=recovery[k%3];
                    var c=new HeatWaterBalance.YieldingContact(speed,-.15,1,e,.01025,.25,2);
                    var load=new double[PlantarAfferents.Pads];
                    var bin=new[]{load};
                    pads.Clear();pads.Observe(0,load);
                    long before=memory.Completed;
                    int first=0;
                    for(int t=1;t<=128;t++){
                        double a=(t-32-delay)*.001;
                        SetDigitLoad(load,0,0,c.SampleLoad(a-.001,a)/40);
                        if(!pads.ObserveBins(pads.Generation,t-1,1,bin))throw new Exception("Burst input");
                        if(first==0&&pads.RisingFoot(t,0).RelayPulses>0)first=t;
                    }
                    if(memory.Completed-before!=(first==0?0:1)||memory.Pending.HasValue||
                        memory.Last.HasValue!=(first!=0)||pads.Bursts(1).Completed!=0)
                        throw new Exception("Burst count");
                    var p=memory.Last.GetValueOrDefault();
                    if(first!=p.Start||first!=p.Onset)throw new Exception("Burst clock");
                    double energy=p.Actual*ReserveUnit/.75;
                    rows.Add(new[]{delay,reverse,i+1,speed,e,first==0?0:first-32,
                        p.Loaded?1:0,p.Incoming,p.Examples,p.Baseline,p.Conditional,p.Actual,
                        energy,energy*.625,-energy*.0625,memory.Compared,memory.BaselineMse,memory.ConditionalMse});
                }
            }
            return rows.ToArray();
        }
        // Keep the 1 ms means unchanged while shifting packet boundaries.
        // Every sequence sees each speed and restitution combination once.
        // A separate point geometry. Only pressure enters the sensory model.
        // Shift the entry time and speed together, then hold each fixed in
        // turn to distinguish a sampling effect from a change of load.
        static void TransferContact(PlantarAfferents pads,double speed,double entryMs,
            double restitution,int batch){
            var impact=new HeatWaterBalance.YieldingContact(speed,-.15,1,restitution,.01025,.25,2);
            pads.Clear();pads.Observe(0,new double[PlantarAfferents.Pads]);
            for(int start=0;start<128;){
                int width=batch==0?1:Math.Min(128-start,start==0?batch:32);
                var packet=new double[width][];
                for(int j=0;j<width;j++){
                    double a=(start+j-32-entryMs)*.001;
                    packet[j]=new double[PlantarAfferents.Pads];
                    SetDigitLoad(packet[j],0,0,impact.SampleLoad(a,a+.001)/40);
                }
                if(!pads.ObserveBins(pads.Generation,start,1,packet))throw new Exception("Transfer bins");
                start+=width;
            }
        }
        static double[][] EntryTransferRows(){
            var rows=new List<double[]>();
            double[] rebound={.25,.5,1};
            int pair=0;
            for(int speed=170;speed<=330;speed+=10)
            foreach(int nominal in new[]{4,7})foreach(double e in rebound)foreach(int packet in new[]{0,21}){
                pair++;
                foreach(int gain in new[]{0,-400,400}){
                    var entry=SwitchedEntry(speed*nominal*.001,speed,0,gain,.003);
                    if(entry[0]<=3||entry[0]>=10)throw new Exception("Entry outside interval");
                    // Modes 1 and 2 are counterfactual controls. The neutral
                    // contact and mode 3 follow the actual calculated path.
                    for(int mode=gain==0?0:1;mode<=(gain==0?0:3);mode++){
                        var pads=new PlantarAfferents(true);
                        // Each probe starts with the same completed contacts.
                        // No changed trajectory can teach another probe.
                        for(int i=0;i<24;i++)TransferContact(pads,
                            .175+.009*((i*7)%17),i%2==0?3.375:6.875,rebound[i%3],i%4==0?21:0);
                        double t=(mode&1)!=0?entry[0]:nominal;
                        double v=((mode&2)!=0?entry[1]:speed)*.001;
                        var timing=pads.Bursts(0).Timing;
                        long before=timing.Completed;
                        TransferContact(pads,v,t,e,packet);
                        var p=timing.Last.GetValueOrDefault();
                        if(timing.Pending.HasValue||timing.Completed!=before+(p.Onset>0?1:0)||
                           p.Onset>0&&(p.MinimumCost>p.Actual||p.AdaptiveCost<p.MinimumCost||
                           p.BoundContext<4||p.Start<p.Onset||p.Age>=32))
                            throw new Exception("Transfer timing");
                        double refill=p.Actual*ReserveUnit/.75;
                        rows.Add(new[]{(double)pair,speed,nominal,e,packet,gain,mode,t,v,before,
                            p.Onset>0?p.Onset-32:0,p.Onset>0?p.Start-32:0,p.Examples,
                            p.BoundContext,p.BoundSamples,p.BoundShare,p.WithRelays,p.MinimumOnly,
                            p.WithBounds,p.AdaptiveCost,p.Actual,refill,refill*.625,-refill*.0625,
                            p.ReleaseContext,p.SentIfReleased,p.ArrivedIfReleased,p.RelayedIfReleased,
                            p.IfReleased,p.ReleaseSamples,p.ReleaseShare,p.WithRelease});
                    }
                }
            }
            return rows.ToArray();
        }
        static double[][] BurstTimingRows(){return TimedContacts(false);}
        static double[][] PressureLagRows(){return TimedContacts(true);}
        static double[][] NextPressureRows(){return TimedContacts(true,true);}
        static double[][] PressureClockRows(){return TimedContacts(true,true,true);}
        static double[][] TimedContacts(bool compareLag,bool nextPressure=false,bool mixed=false){
            var speeds=ClosingWorkRows().SelectMany(r=>new[]{r[12]/1000,r[13]/1000})
                .Distinct().OrderBy(v=>v).ToArray();
            int n=3*speeds.Length;
            var rows=new List<double[]>();
            double[] recovery={.25,.5,1};
            int[] shifts=compareLag?new[]{0,4,8,12,16,19,20,21,22,24,28}:new[]{-4,0,4,8,12,16,20,24,28};
            if(nextPressure)shifts=new[]{-4,19,21};
            foreach(double delay in compareLag?new[]{.375,.875}:new[]{.375})
            for(int order=0;order<3;order++)for(int cycle=0;cycle<shifts.Length;cycle++){
                var pads=new PlantarAfferents(true);
                var timing=pads.Bursts(0).Timing;
                var seen=new HashSet<int>();
                for(int i=0;i<n;i++){
                    int k=order==0?i:order==1?n-1-i:i*397%n;
                    if(!seen.Add(k))throw new Exception("Repeated speed pair");
                    // Rotate the three delivery schedules within a sequence.
                    // Across cycles each physical impact sees each schedule.
                    int shift=shifts[mixed?(i/3+i%3+cycle)%3:cycle];
                    double v=speeds[k/3],e=recovery[k%3];
                    var contact=new HeatWaterBalance.YieldingContact(v,-.15,1,e,.01025,.25,2);
                    pads.Clear();pads.Observe(0,new double[PlantarAfferents.Pads]);
                    int first=0;
                    for(int start=0;start<128;){
                        int width=shift<0?1:Math.Min(128-start,start==0&&shift>0?shift:32);
                        var packet=new double[width][];
                        for(int j=0;j<width;j++){
                            double a=(start+j-32-delay)*.001;
                            packet[j]=new double[PlantarAfferents.Pads];
                            SetDigitLoad(packet[j],0,0,contact.SampleLoad(a,a+.001)/40);
                        }
                        if(!pads.ObserveBins(pads.Generation,start,1,packet))throw new Exception("Timing packet");
                        for(int t=start+1;t<=start+width&&first==0;t++)
                            if(pads.RisingFoot(t,0).RelayPulses>0)first=t;
                        start+=width;
                    }
                    var p=timing.Last.GetValueOrDefault();
                    if(p.Onset!=first||timing.Pending.HasValue||p.Age<0||p.Age>=32||
                        pads.Bursts(1).Timing.Completed!=0)throw new Exception("Timing clock");
                    if(first!=0&&shift<0){
                        var rolling=pads.Bursts(0).Last.Value;
                        if(p.Age!=0||!Near(rolling.Actual,p.Actual))throw new Exception("Immediate cost");
                        // The fixed and rolling histories coincide only
                        // when every previous delivery was immediate too.
                        if(!mixed&&(p.Examples!=rolling.Examples||
                            p.Examples>0&&(!Near(p.Timed,rolling.Conditional)||!Near(p.Uniform,p.Timed))))
                            throw new Exception("Timing control");
                    }
                    int early=0;
                    if(first!=0){
                        long end=Math.Min(p.Start+PlantarAfferents.DelayMs,p.Onset+32);
                        for(long t=p.Start+1;t<=end;t++)for(int channel=0;channel<3;channel++)
                            early+=pads.RawFoot(t,0,channel).RelayPulses;
                        if(early!=p.FixedRelays||p.FixedCost>p.Actual||p.WithRelays<p.FixedCost)
                            throw new Exception("Resolved relays");
                        int emitted=0,fourth=0;
                        for(int c=0;c<3;c++){
                            emitted+=pads.RawFoot(p.Start+1,0,c).Emitted;
                            if(p.Start+4<=p.Onset+32)
                                fourth+=pads.RawFoot(p.Start+4,0,c).RelayPulses;
                        }
                        if(emitted<p.MinSent||emitted>p.MaxSent||fourth<p.MinFourth||fourth>p.MaxFourth||
                           p.MinimumCost>p.Actual||p.WithBounds<p.MinimumCost||
                           p.IncludesFourth!=(p.Start+4<=p.Onset+32))throw new Exception("Burst bounds");
                    }
                    double energy=p.Actual*ReserveUnit/.75;
                    if(nextPressure){
                        var memory=pads.Persistence(0);
                        var test=memory.Last.GetValueOrDefault();
                        if(memory.Pending.HasValue||test.Mask!=0&&(test.Onset!=first||test.Start!=p.Start||
                           test.Width!=1||test.Mask!=1))throw new Exception("Pressure timing");
                        rows.Add(new[]{delay,order,shift,i+1,v,e,first==0?0:first-32,
                            first==0?0:p.Start-32,test.Mask,test.Examples,test.Drop,test.Prior,
                            test.Forecast,test.Observed,memory.Compared,memory.PriorMse,memory.ForecastMse,
                            energy,energy*.625,-energy*.0625,cycle,test.SpanMs,test.Timed,memory.TimedMse,
                            p.Loaded?1:0,p.Incoming,p.Examples,p.Calibrated,p.Actual,
                            p.Pressure.HasValue?p.Pressure.Value.Examples:-1,
                            p.Pressure.HasValue?p.Pressure.Value.BiasOnly:0,
                            p.Pressure.HasValue?p.Pressure.Value.WithPressure:0,
                            timing.PressureCompared,timing.BeforeMse,timing.BiasMse,timing.PressureMse,
                            p.FixedRelays,p.FixedCost,p.ExpectedRelays,p.WithRelays,timing.Compared,
                            timing.CalibratedMse,timing.WithRelaysMse,
                            p.MinSent,p.MaxSent,p.ExpectedSent,p.MinFourth,p.MaxFourth,p.ExpectedFourth,
                            p.MinimumCost,p.WithBounds,timing.BoundedMse,
                            p.BoundContext,p.BoundSamples,p.BoundShare,p.MinimumOnly,p.AdaptiveCost,
                            timing.MinimumOnlyMse,timing.AdaptiveMse,
                            p.ReleaseContext,p.SentIfReleased,p.ArrivedIfReleased,p.RelayedIfReleased,
                            p.IfReleased,p.ReleaseSamples,p.ReleaseShare,p.WithRelease,
                            timing.ReleasedMse,timing.HalfReleaseMse,timing.WithReleaseMse});
                    }else if(compareLag){
                        if(first>0&&p.PressureLag!=first-33)throw new Exception("Pressure lag");
                        rows.Add(new[]{delay,order,shift,i+1,v,e,first==0?0:first-32,
                            p.Loaded?1:0,p.Age,p.Incoming,p.Examples,p.PressureLag??-1,p.Matching,
                            p.Timed,p.ByLag,p.Actual,energy,energy*.625,-energy*.0625,
                            timing.Compared,timing.Matched,timing.TimedMse,timing.LagMse,
                            p.LagShare,p.Calibrated,timing.EqualMse,timing.CalibratedMse});
                    }else rows.Add(new[]{(double)order,shift,i+1,v,e,first==0?0:first-32,
                        p.Loaded?1:0,p.Age,p.Incoming,p.Examples,p.Uniform,p.Timed,p.Actual,
                        energy,energy*.625,-energy*.0625,timing.Compared,timing.UniformMse,timing.TimedMse});
                }
            }
            return rows.ToArray();
        }
        static void PressureLagChecks(){
            var pads=new PlantarAfferents(true);
            var zero=new double[PlantarAfferents.Pads];
            var high=new double[PlantarAfferents.Pads];
            SetDigitLoad(high,1,3,1);
            var m=pads.Bursts(1).Timing;
            for(int run=0;run<4;run++){
                pads.Clear();pads.Observe(0,zero);
                for(int i=0;i<2;i++)pads.ObserveBins(pads.Generation,125*i,125,new[]{zero});
                long before=m.Compared;
                var packet=Enumerable.Repeat(high,24).ToArray();
                if(run==1)packet[2]=zero;
                if(run==2)packet[22]=zero;
                if(!pads.ObserveBins(pads.Generation,250,1,packet))throw new Exception("Lag bins");
                var p=m.Pending.Value;
                if(run==1){
                    Check(!p.PressureLag.HasValue&&p.Matching==0&&Near(p.ByLag,p.Timed),
                        "İki basınç başlangıcı varsa süre uydurulmuyor");
                }else if(p.PressureLag!=p.Onset-251||p.Matching!=(run==0?0:1)||pads.PressureLag(p.Onset,0).HasValue)
                    throw new Exception("Pressure history");
                if(run==2)continue;
                pads.ObserveBins(pads.Generation,274,1,Enumerable.Repeat(high,64).ToArray());
                if(m.Compared!=before+(run==0?0:1)||m.Last.Value.ByLag!=p.ByLag)throw new Exception("Lag update");
            }
            Check(m.Compared==2&&m.Matched==1&&m.Completed==3&&m.Last.Value.Matching==1&&
                m.Last.Value.Examples==2&&pads.Bursts(0).Timing.Completed==0,
                "Süre belleği kesilen aralığı öğrenmiyor, belirsiz süre yalnız genel hesaba giriyor");
            long tick=m.Last.Value.Onset;
            var lag=pads.PressureLag(tick,1);
            for(int i=0;i<2;i++)pads.ObserveBins(pads.Generation,pads.ElapsedMs,125,new[]{zero});
            Check(lag.HasValue&&!pads.PressureLag(tick,1).HasValue&&!pads.PressureLag(pads.ElapsedMs+1,1).HasValue,
                "Halka kaydından çıkan başlangıç, sonraki parmakla karıştırılmıyor");
            int scored=0,positive=0,negative=0;
            var xy=new double[2];var xx=new double[2];
            double error=0;
            foreach(var r in PressureLagRows()){
                if(r[3]==1){Array.Clear(xy,0,2);Array.Clear(xx,0,2);error=0;}
                if(r[6]==0||r[10]==0)continue;
                int key=(int)r[7];
                double share=Math.Min(1,Math.Max(0,(4.5+xy[key])/(9+xx[key])));
                double gap=r[14]-r[13],estimate=r[13]+share*gap;
                error+=(estimate-r[15])*(estimate-r[15]);
                if(!Near(share,r[23])||!Near(estimate,r[24])||!Near(error/r[19],r[26]))
                    throw new Exception("Pressure calibration");
                if(share>.5)positive++;
                if(share<.5)negative++;
                xy[key]+=gap*(r[15]-r[13]);xx[key]+=gap*gap;
                if(r[11]!=r[6]-1||r[12]>r[10]||r[14]<2*r[9]||
                    r[12]==0&&!Near(r[13],r[14])||!Near(r[17],-10*r[18])||
                    !Near(r[16]*.75,r[15]*ReserveUnit))throw new Exception("Lag accounting");
                scored++;
            }
            Check(positive>0&&negative>0,"Süre bilgisinin payı yalnız önceki hatalarla iki yönde de değişiyor");
            var fit=new ForecastCalibration();
            Check(!fit.Learn(2,2,9,3)&&fit.Share==.5&&fit.Learn(2,5,5,3)&&fit.Share==.75&&
                !fit.Learn(2,5,double.NaN,3)&&fit.Share==.75&&fit.Learn(2,5,2,3)&&fit.Share==.5,
                "Aynı tahmin ve geçersiz sonuç güveni değiştirmiyor, karşıt kanıt dengeliyor");
            Check(scored>0,"Süreli tahmin varış bedelini kapsıyor, önceki örnek yoksa genel zamanlama korunuyor");
        }
        static void BurstTimingChecks(){
            var pads=new PlantarAfferents(true);
            var zero=new double[PlantarAfferents.Pads];var high=new double[PlantarAfferents.Pads];
            SetDigitLoad(high,0,2,1);
            var m=pads.Bursts(0);var profile=m.Timing;
            var path=Enumerable.Repeat(zero,32).Concat(Enumerable.Repeat(high,90)).ToArray();
            int onset=0;bool correct=true;
            for(int d=0;d<=32;d++){
                pads.Clear();pads.Observe(0,zero);
                if(d==0){
                    for(int i=0;i<80&&onset==0;i++){
                        if(!pads.ObserveBins(pads.Generation,i,1,new[]{path[i]}))throw new Exception("Bin");
                        if(pads.RisingFoot(i+1,0).RelayPulses>0)onset=i+1;
                    }
                }else if(!pads.ObserveBins(pads.Generation,0,1,path.Take(onset+d).ToArray()))
                    throw new Exception("Burst packet");
                if(d==32)break;
                var p=profile.Pending.Value;
                if(p.Start!=onset+d||p.Onset!=onset||p.Examples!=d||profile.Completed!=d)
                    throw new Exception("Frozen timing");
                pads.ObserveBins(pads.Generation,onset+d,1,Enumerable.Repeat(high,32-d).ToArray());
                double total=0;int carried=0;
                for(int t=onset+d+1;t<=onset+32;t++)for(int c=0;c<3;c++){
                    var w=pads.RawFoot(t,0,c);
                    if(t-onset-d<=3)carried+=w.Arrivals;
                    total+=w.Emitted+2*w.Arrivals+.5*w.RelayPulses;
                }
                correct&=profile.Last.Value.Actual==total&&p.Incoming==carried&&
                    (d==0||Near(p.Timed,total))&&profile.Compared==d&&m.Pending.HasValue==(d!=0);
            }
            Check(correct&&profile.Compared==31&&profile.TimedMse<1e-20&&profile.UniformMse>0,
                "Aynı basınç dizisinde 32 teslim anı için kalan sinyal maliyeti doğru");
            Check(!profile.Pending.HasValue&&!profile.Last.HasValue&&profile.Completed==32&&m.Completed==1,
                "Süresi dolan veri ve yarım kalan uzun tahmin, tamamlanan kısa hesabı değiştirmiyor");
            pads.Clear();pads.Observe(0,zero);
            pads.ObserveBins(pads.Generation,0,1,path.Take(onset).ToArray());
            pads.Clear();pads.Observe(0,zero);pads.ObserveBins(pads.Generation,0,1,path.Take(onset).ToArray());
            Check(profile.Pending.Value.Examples==32&&profile.Compared==31,
                "Yarım kalan basınç aralığı zamanlama belleğine girmiyor");
            int scored=0;
            foreach(var r in BurstTimingRows()){
                if(r[5]==0||r[9]==0)continue;
                if(r[10]<2*r[8]||r[11]<2*r[8]||r[12]<2*r[8]||
                    !Near(r[14],-10*r[15])||!Near(r[13]*.75,r[12]*ReserveUnit))
                    throw new Exception("Timed signal cost");
                scored++;
            }
            Check(scored>0,"Teslimden sonraki atımların ısı ve su hesabına önceki gider girmiyor");
        }
        static void BurstDemandChecks(){
            var pads=new PlantarAfferents(true);
            var zero=new double[PlantarAfferents.Pads];
            var high=new double[PlantarAfferents.Pads];
            SetDigitLoad(high,1,1,1);SetDigitLoad(high,1,2,1);
            var m=pads.Bursts(1);
            for(int repeat=0;repeat<3;repeat++){
                pads.Clear();pads.Observe(0,zero);
                var packet=Enumerable.Repeat(zero,32).Concat(Enumerable.Repeat(high,24)).ToArray();
                if(!pads.ObserveBins(pads.Generation,0,1,packet))throw new Exception("Input");
                Check(m.Pending.HasValue&&m.Pending.Value.Start==56&&m.Pending.Value.Onset<56&&
                    m.Pending.Value.Loaded&&m.Pending.Value.Examples==Math.Max(0,repeat-1)&&
                    !m.Last.HasValue&&pads.Bursts(0).Completed==0,
                    "İki parmağın aynı andaki artışı tek örnek, tahmin teslimden sonra başlıyor");
                if(repeat==0)continue;
                pads.ObserveBins(pads.Generation,56,31,new[]{high});
                var prediction=m.Pending.Value;
                if(pads.ObserveBins(pads.Generation,56,1,packet))throw new Exception("Duplicate packet");
                pads.ObserveBins(pads.Generation,87,93,new[]{repeat==1?high:zero});
                double actual=0;
                for(int t=57;t<=88;t++)for(int c=0;c<3;c++){
                    var w=pads.RawFoot(t,1,c);
                    actual+=w.Emitted+2*w.Arrivals+.5*w.RelayPulses;
                }
                Check(m.Completed==repeat&&m.Last.Value.Actual==actual&&m.Compared==repeat-1&&
                    m.Last.Value.Conditional==prediction.Conditional&&m.Last.Value.Start==56,
                    "Kesilen tahmin öğrenilmiyor, uzun ölçüm tam 32 ms sonunda puanlanıyor");
            }
            pads.ObserveBins(pads.Generation,180,80,new[]{zero});
            string label=CareReading.BurstLine(pads,.260);
            Check(label!=""&&label==CareReading.BurstLine(pads,.260)&&CareReading.BurstLine(pads,.5)==""&&
                m.Compared==1&&pads.Bursts(0).Compared==0,
                "Ayak belleği ve tahmin hatası panel yenilemesinden bağımsız");
            pads.Clear();pads.Observe(0,zero);
            pads.ObserveBins(pads.Generation,0,1,Enumerable.Repeat(zero,32).Concat(Enumerable.Repeat(high,90)).ToArray());
            Check(!m.Pending.HasValue&&m.Completed==2&&!m.Last.HasValue,
                "Paket geldiğinde eskimiş artış atımı yeni tahmin açmıyor");
            int scored=0;
            foreach(var r in BurstDemandRows()){
                if(r[5]==0||r[8]==0)continue;
                if(r[11]<2*r[7]||r[10]<2*r[7]||r[9]<2*r[7]||
                    !Near(r[13],-10*r[14])||!Near(r[12]*.75,r[11]*ReserveUnit))
                    throw new Exception("Burst cost");
                scored++;
            }
            Check(scored>0,"Aynı başlangıçtaki iki tahminin taşıdığı atımlar ve enerji hesabı korunuyor");
        }
        static void RelaySupportChecks(){
            var load=new double[PlantarAfferents.Pads];
            var stream=new PlantarAfferents();
            stream.Observe(0,load);
            var bin=new[]{load};
            int total=0,unloaded=0;
            for(int t=1;t<=512;t++){
                for(int digit=0;digit<8;digit++){
                    int active=(t+digit*7)%46;
                    for(int j=0;j<3;j++)load[digit*3+j]=active<16&&(digit%2==0||j!=digit%3)?1:0;
                }
                if(!stream.ObserveBins(stream.Generation,t-1,1,bin))throw new Exception("Support bin");
                var tick=stream.SupportAt(t*.001,1).Value;
                total+=tick.Rising;unloaded+=tick.WithoutPressure;
                if(t<250&&stream.SupportAt(t*.001,250).HasValue)throw new Exception("Short history");
            }
            var last=stream.SupportAt(.512,250).Value;
            int rises=0,empty=0;
            for(int digit=0;digit<8;digit++){
                var single=new PlantarAfferents();Array.Clear(load,0,load.Length);single.Observe(0,load);
                for(int t=1;t<=512;t++){
                    bool active=(t+digit*7)%46<16;
                    SetDigitLoad(load,0,0,active?1:0);
                    if(digit%2==1)load[2]=0;
                    single.Observe(t*.001,load);
                    int n=single.RisingFoot(t,0).RelayPulses;
                    if(t>262){rises+=n;if(!active)empty+=n;}
                }
            }
            Check(total>last.Rising&&unloaded>=empty&&rises>empty&&empty>0&&last.Rising==rises&&last.WithoutPressure==empty&&
                last.Means==rises&&last.Interpolated==0,"Sekiz parmakta son 250 ms kendi basıncıyla eşleşiyor, eski atımlar siliniyor");
            string label=CareReading.SupportLine(stream,.512);
            Check(label.Length>0&&label==CareReading.SupportLine(stream,.512)&&
                !stream.SupportAt(.512,251).HasValue&&!stream.SupportAt(.512,0).HasValue&&
                CareReading.SupportLine(stream,.7)==""&&stream.ElapsedMs==512,
                "Süresi geçen veya eksik basınç penceresi gösterilmiyor, panel okumaları süre eklemiyor");
            stream.Clear();Array.Clear(load,0,load.Length);stream.Observe(1,load);
            for(int t=1;t<=10;t++){
                SetDigitLoad(load,1,3,t%2);
                stream.Observe(1+t*.025,load);
            }
            var interpolated=stream.SupportAt(1.25,250).Value;
            Check(interpolated.Interpolated>0&&interpolated.Means==0&&interpolated.Interpolated<=interpolated.Rising,
                "Ölçümler arası hesaplanan atım, doğrudan ölçüm veya aralık ortalaması sayılmıyor");
            int edge=0;
            foreach(var r in RelaySupportRows()){
                if(r[6]>r[5]||r[8]>r[7]||r[11]>r[6]||r[9]+r[10]+r[11]>8||
                    !Near(r[13],r[12]*ReserveUnit/.75*.625)||!Near(r[13],-10*r[14]))
                    throw new Exception("Support timing");
                if(r[10]>0)edge++;
            }
            Check(edge>0,"Basınç ortalaması pozitifken bile atım anında fiziksel yük kalkmış olabiliyor");
        }
        static void TissueFilterChecks(){
            PressureLagChecks();
            BurstTimingChecks();
            BurstDemandChecks();
            RelaySupportChecks();
            var p=new PlantarAfferents(true);var q=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];
            p.Observe(0,load);q.Observe(0,load);
            var bin=new[]{load};
            double fast=0,slow=0;bool distinct=false;
            for(int t=1;t<=512;t++){
                double level=t<=80?1:t<=160?0:(t*73%127)/126.0;
                load[0]=level;
                if(!p.ObserveBins(p.Generation,t-1,1,bin)||!q.ObserveBins(q.Generation,t-1,1,bin))
                    throw new Exception("Tissue bin");
                // Independent partial fractions of the two-pole filter.
                fast=level+(fast-level)*Math.Exp(-1.0/12);
                slow=level+(slow-level)*Math.Exp(-1.0/60);
                if(!Near(p.Strain(0),fast)||p.Strain(0)!=q.Strain(0)||!Near(p.Reference(0),(5*slow-fast)/4)||
                    p.Reference(1)!=0||p.Reference(0)<0||p.Reference(0)>1)throw new Exception("Filtered strain");
                if(t==1)distinct=p.Reference(0)>0&&p.Reference(0)<q.Reference(0);
            }
            Check(distinct,"Basınç altında doku aynı kalıyor, yavaş referans ilk milisaniyedeki değişimi izliyor");
            load[0]=.4;p.Observe(1,load);
            Check(p.ElapsedMs==0&&p.Reference(0)==.4,"Ölçüm kesilince eski referans yeni ayağa taşınmıyor");
            int n=0,changed=0;
            foreach(var r in TissueLagRows()){
                if(r[5]+r[6]+r[7]+r[8]!=8||r[9]+r[10]>r[5]||r[11]>r[5]+r[8]||
                    r[12]>r[5]+r[7]||r[13]+r[14]>8)throw new Exception("Unpaired conditions");
                for(int offset=0;offset<2;offset++)
                    if(!Near(r[17+offset],r[15+offset]*ReserveUnit/.75*.625)||
                        !Near(r[17+offset],-10*r[19+offset]))throw new Exception("Thermal balance");
                n++;if(r[13]+r[14]>0)changed++;
            }
            Check(n==28620&&changed>0,
                "Aynı basıncın iki hesabında değişen atımların enerji, ısı ve su karşılıkları izleniyor");
        }
        // One clock for relative motion, sensor events and the extra
        // respiratory loss. Keep mechanical heat separate from signal heat.
        static double[][] ContactEnergyRows(){
            var rows=new List<double[]>();
            var speeds=ClosingWorkRows().SelectMany(r=>new[]{r[12]/1000,r[13]/1000})
                .Distinct().OrderBy(v=>v).ToArray();
            foreach(double delay in new[]{.375,.875})foreach(double v in speeds)
            foreach(double e in new[]{.25,.5,1.0}){
                var c=new HeatWaterBalance.YieldingContact(v,-.15,1,e,.01025,.25,2);
                var pads=new PlantarAfferents(true);
                var stream=BreathingFeet(pads,40);
                var input=new double[PlantarAfferents.Pads];
                var bin=new[]{input};
                pads.Observe(0,input);
                for(int t=1;t<=128;t++){
                    double a=(t-33-delay)*.001;
                    double load=c.SampleLoad(a,a+.001);
                    SetDigitLoad(input,0,0,load/40);
                    if(!pads.ObserveBins(pads.Generation,t-1,1,bin))throw new Exception("Contact input");
                    if(t<=32||t>64&&t<128)continue;
                    double age=(t-32-delay)*.001;
                    var motion=c.At(age);
                    var work=c.EnergyAt(age);
                    var signals=stream.Read(t*.001);
                    var rising=pads.RisingFoot(t,0);
                    var body=signals.Body;
                    var events=signals.Signals;
                    double cost=events.Emissions+2*events.Arrivals+.5*events.Relays;
                    double inputJ=body.MetabolicJ.Value-2*body.Seconds;
                    double lost=body.RespiratoryMg.Value-.125*body.Seconds;
                    rows.Add(new[]{delay,v,e,t-32,1000*age,load,motion.ForcePerKg,motion.ClearanceM,
                        work.RelativeJ,work.ElasticJ,work.ReturnedJ,work.Loss.EnergyJ,work.Loss.HeatJ,
                        rising.Emitted,rising.Arrivals,rising.RelayPulses,cost,inputJ,body.UnreplenishedJ,
                        body.StoredJ.Value-.75*body.Seconds,lost,signals.PendingBreathMg,body.WaterChangeMg.Value});
                }
            }
            return rows.ToArray();
        }
        static void ShortWindowChecks(){
            int verified=0;
            for(int left=1;left<=5;left++){
                var p=new HeatWaterBalance.BurstTiming.Estimate{
                    Onset=50,Start=82-left,Incoming=1,FixedRelays=2,MinSent=3
                };
                if(left>=4)p.MinFourth=1;
                if(p.FirstPrice!=(left>=4?3:1)||p.MinimumCost!=(left>=4?12.5:6))
                    throw new Exception("Short window");
                verified++;
            }
            Check(verified==5,"Son üç adımda çıkan sinyalin maliyeti var, daha sonra ulaşması aynı aralığa yazılmıyor");
        }
        static void UnloadedSignalChecks(){
            var random=new Random(4129);
            int checkedWindows=0,late=0;
            var zero=new double[PlantarAfferents.Pads];
            foreach(bool coupled in new[]{false,true}){
                var pads=new PlantarAfferents(coupled);
                if(pads.IfUnloaded(0,1).HasValue)throw new Exception("Missing state");
                for(int trial=0;trial<32;trial++){
                    pads.Clear();pads.Observe(0,zero);
                    int start=36+trial;
                    for(int t=0;t<start;t++){
                        var input=new double[PlantarAfferents.Pads];
                        for(int i=0;i<input.Length;i++)input[i]=random.NextDouble();
                        if(!pads.ObserveBins(pads.Generation,t,1,new[]{input}))throw new Exception("Input");
                    }
                    var predicted=new PlantarAfferents.ReleaseWindow[2,32];
                    for(int foot=0;foot<2;foot++)for(int n=1;n<=32;n++)
                        predicted[foot,n-1]=pads.IfUnloaded(foot,n).Value;
                    if(!pads.ObserveBins(pads.Generation,start,1,Enumerable.Repeat(zero,32).ToArray()))
                        throw new Exception("Continuation");
                    for(int foot=0;foot<2;foot++){
                        var observed=new PlantarAfferents.ReleaseWindow();
                        double weight=0;
                        for(int n=1;n<=32;n++){
                            for(int c=0;c<3;c++){
                                observed.Include(pads.RawFoot(start+n,foot,c));
                                weight+=pads.ReleaseTick(start+n,foot,c).Sum;
                            }
                            var p=predicted[foot,n-1];
                            if(p.Emitted!=observed.Emitted||p.Arrivals!=observed.Arrivals||
                               p.RelayPulses!=observed.RelayPulses||!Near(p.Sum,weight))
                                throw new Exception("Unloaded preview");
                            checkedWindows++;
                        }
                        if(observed.Emitted>0)late++;
                    }
                }
            }
            Check(checkedWindows==4096&&late>0,
                "Sıfır basınçta iki ayağın doku ve sinaps kopyaları 1 ile 32 ms arasında gerçek devamla uyuşuyor");
        }
        static void EarlyRelayChecks(){
            UnloadedSignalChecks();
            ShortWindowChecks();
            var random=new Random(4716);
            int snapshots=0,simultaneous=0;
            foreach(bool coupled in new[]{false,true}){
                var pads=new PlantarAfferents(coupled);
                var input=new double[PlantarAfferents.Pads];
                pads.Observe(0,input);
                for(int t=1;t<=750;t++){
                    for(int i=0;i<input.Length;i++)
                        input[i]=t<150?(t%50<25?1:0):random.NextDouble();
                    pads.Observe(.001*t,input);
                    if(t<3)continue;
                    var copy=new PlantarAfferents.FootTail(pads);
                    var prefix=new PlantarAfferents.RelayPrefix[2];
                    for(int step=1;step<=PlantarAfferents.DelayMs;step++)for(int foot=0;foot<2;foot++){
                        var w=copy.Advance(t+step,foot,true,true);
                        prefix[foot].Arrivals+=w.Arrivals;
                        prefix[foot].Pulses+=w.RelayPulses;
                        if(prefix[foot].FirstMs==0&&copy.RisingMask!=0){
                            prefix[foot].FirstMs=step;prefix[foot].FirstDigits=copy.RisingMask;
                            if((copy.RisingMask&(copy.RisingMask-1))!=0)simultaneous++;
                        }
                        var got=pads.Committed(foot,step).Value;
                        if(got.Length!=step||got.Pulses!=prefix[foot].Pulses||
                           got.Arrivals!=prefix[foot].Arrivals||got.Arrivals!=pads.DueFromQueue(foot,step)||
                           got.FirstMs!=prefix[foot].FirstMs||got.FirstDigits!=prefix[foot].FirstDigits)
                            throw new Exception("Synapse snapshot");
                        snapshots++;
                    }
                }
            }
            Check(snapshots==8976&&simultaneous>0,
                "İlk üç adımda tek tek sinapsların hesabı iki ayağın tam kopyasıyla ve aynı anda ateşleyen parmaklarla uyuşuyor");
        }
        static void PressureCostChecks(){
            EarlyRelayChecks();
            var pads=new PlantarAfferents();
            var load=new double[PlantarAfferents.Pads];
            var left=pads.Bursts(0).Timing;
            var right=pads.Bursts(1).Timing;
            HeatWaterBalance.BurstTiming.Estimate interrupted=default(HeatWaterBalance.BurstTiming.Estimate);
            for(int trial=0;trial<6;trial++){
                pads.Clear();Array.Clear(load,0,load.Length);pads.Observe(0,load);
                int t=0;
                for(;!right.Pending.HasValue&&t<90;){
                    t++;SetDigitLoad(load,1,2,t>40?1:0);pads.Observe(t*.001,load);
                }
                var open=right.Pending.Value;
                var pressure=pads.Persistence(1).Pending.Value;
                if((trial>0)!=open.Pressure.HasValue)throw new Exception("Pressure history");
                if(trial==1){interrupted=open;continue;}
                if(trial==2)Check(open.BoundContext<4&&open.BoundContext==interrupted.BoundContext&&
                    open.Examples==interrupted.Examples&&open.BoundSamples==interrupted.BoundSamples&&
                    open.BoundShare==interrupted.BoundShare&&open.AdaptiveCost==interrupted.AdaptiveCost&&
                    open.ReleaseSamples==interrupted.ReleaseSamples&&open.ReleaseContext<2&&
                    open.ReleaseShare==interrupted.ReleaseShare&&open.WithRelease==interrupted.WithRelease,
                    "Yarım kesilen temas ağırlığı, örnek sayısını veya sonraki tahmini değiştirmiyor");
                if(trial>1&&(open.Pressure.Value.Examples!=trial-2||
                    open.Pressure.Value.Fraction!=pressure.Timed))throw new Exception("Unfinished burst learned");
                int end=t+32;
                if(trial%2==0)Array.Clear(load,0,load.Length);
                for(;t<end;t++){
                    long count=right.PressureCompared;
                    pads.Observe((t+1)*.001,load);
                    if(t+1<end&&(right.PressureCompared!=count||
                       !open.Pressure.Equals(right.Pending.Value.Pressure)))throw new Exception("Early feedback");
                }
            }
            Check(right.PressureCompared==3&&left.PressureCompared==0,
                "Basınç tahmini sinyal maliyeti için bir kez kullanılıyor, yarım kalan temas ve öbür ayak örnek eklemiyor");
            pads.Clear();Array.Clear(load,0,load.Length);pads.Observe(0,load);
            for(int t=0;t<100;t++){
                SetDigitLoad(load,1,2,t>=40?1:0);
                if(!pads.ObserveBins(pads.Generation,t,1,new[]{load}))throw new Exception("One bin");
            }
            var bin=right.Last.Value;
            Check(bin.ReleaseContext>=2&&bin.ReleaseSamples==0&&bin.ReleaseShare==.5,
                "Sıfır yük olasılığına verilen ağırlık başka örnekleme türünden gelmiyor");
            Check(bin.BoundContext>=4&&bin.BoundSamples==0&&bin.BoundShare==.5,
                "Aralık ortalaması düzeltme payını önceki nokta örneklerinden almıyor");
            Check(!right.Last.Value.Pressure.HasValue&&right.PressureCompared==3,
                "Nokta ölçümlerinden öğrenilen maliyet aralık ortalamasına taşınmıyor");
        }
        static void PressureClockChecks(){
            PressureCostChecks();
            double weight=0,cross=0,target=0,squared=0,rhs=0;
            int samples=0;long seen=0;
            double e0=0,e1=0,e2=0;
            int pairs=0,shortened=0,resolved=0;
            double original=0,revised=0,bounded=0;
            int one=0,changed=0,priorUpdates=0,up=0,down=0;
            double floorLoss=0,learnedLoss=0;
            double noLoadLoss=0,halfLoss=0,mixedLoss=0;
            int noLoadLower=0,noLoadHigher=0;
            var release=new double[2,3];
            var products=new double[4,3];
            double x=0,y=0,z=0,xx=0,zz=0,xy=0,zy=0,xz=0,sum=0;
            int n=0,lower=0,higher=0;
            foreach(var r in PressureClockRows()){
                if(r[3]==1){
                    x=y=z=xx=zz=xy=zy=xz=sum=0;n=0;
                    weight=cross=target=squared=rhs=e0=e1=e2=0;samples=0;seen=0;
                    original=revised=bounded=0;pairs=0;
                    floorLoss=learnedLoss=0;Array.Clear(products,0,products.Length);
                    noLoadLoss=halfLoss=mixedLoss=0;Array.Clear(release,0,release.Length);
                }
                if(r[26]>0){
                    double current=r[27]+.5*(r[36]-r[38]);
                    if(!Near(current,r[39])||!Near(r[37],r[25]*2+r[36]*.5)||
                       r[37]>r[28]||r[39]<r[37])throw new Exception("Relay replacement");
                    if(r[7]-r[6]>29)shortened++;
                    if(r[36]>0)resolved++;
                    original+=(r[27]-r[28])*(r[27]-r[28]);
                    revised+=(current-r[28])*(current-r[28]);
                    pairs++;
                    if(r[40]!=pairs||!Near(r[41],original/pairs)||!Near(r[42],revised/pairs))
                        throw new Exception("Relay scores");
                    bool reached=r[7]-r[6]<=28;
                    if(!reached&&(r[46]!=0||r[47]!=0||r[48]!=0))throw new Exception("Too late");
                    double price=reached?3:1;
                    double rest=current-price*r[45]-.5*r[48];
                    double estimate=rest+price*Math.Min(r[44],Math.Max(r[43],r[45]))+
                        .5*Math.Min(r[47],Math.Max(r[46],r[48]));
                    bounded+=(estimate-r[28])*(estimate-r[28]);
                    if(!Near(r[49],r[37]+price*r[43]+.5*r[46])||!Near(r[50],estimate)||
                       !Near(r[51],bounded/pairs))throw new Exception("Bounded prediction");
                    // Compute directly in signal units, before seeing this outcome.
                    int context=(int)r[24]+(r[43]>0||r[46]>0?2:0);
                    double share=Math.Min(1,Math.Max(0,(4.5+products[context,0])/(9+products[context,1])));
                    double floor=Math.Max(r[49],r[39]),difference=r[50]-floor;
                    double adapted=(1-share)*floor+share*r[50];
                    floorLoss+=(floor-r[28])*(floor-r[28]);
                    learnedLoss+=(adapted-r[28])*(adapted-r[28]);
                    if(r[52]!=context+4||r[53]!=products[context,2]||!Near(r[54],share)||
                       !Near(r[55],floor)||!Near(r[56],adapted)||r[56]<r[49]||
                       !Near(r[57],floorLoss/pairs)||!Near(r[58],learnedLoss/pairs))
                        throw new Exception("Signal calibration");
                    if(Math.Abs(difference)>3e-12){
                        if(r[53]>0)priorUpdates++;
                        if(share>.5)up++;
                        if(share<.5)down++;
                        products[context,0]+=difference*(r[28]-floor);
                        products[context,1]+=difference*difference;
                        products[context,2]++;
                    }
                    int key=(int)r[59]-2;
                    double noLoad=r[60]+2*r[61]+.5*r[62],change=noLoad-r[56];
                    double w=Math.Max(0,Math.Min(1,(4.5+release[key,0])/(9+release[key,1])));
                    double predicted=(1-w)*r[56]+w*noLoad;
                    noLoadLoss+=Math.Pow(noLoad-r[28],2);
                    halfLoss+=Math.Pow((r[56]+noLoad)/2-r[28],2);
                    mixedLoss+=Math.Pow(predicted-r[28],2);
                    if(noLoad<r[49]||r[63]!=noLoad||r[64]!=release[key,2]||!Near(r[65],w)||
                       !Near(r[66],predicted)||!Near(r[67],noLoadLoss/pairs)||
                       !Near(r[68],halfLoss/pairs)||!Near(r[69],mixedLoss/pairs))
                        throw new Exception("Unloading correction");
                    if(noLoad<r[28])noLoadLower++;
                    if(noLoad>r[28])noLoadHigher++;
                    if(Math.Abs(change)>3e-12){
                        release[key,0]+=change*(r[28]-r[56]);
                        release[key,1]+=change*change;
                        release[key,2]++;
                    }
                    if(!Near(current,estimate))changed++;
                    if(r[7]-r[6]==31&&r[43]==r[44]){
                        if(!Near(estimate,r[28]))throw new Exception("Final tick");
                        one++;
                    }
                }
                if(r[29]>=0){
                    if(r[24]!=1||r[26]==0||r[9]==0||r[29]!=samples)throw new Exception("Pressure cue");
                    double h=(32+r[6]-r[7])/32,signal=r[22],residual=r[28]-r[27];
                    if(samples>0){
                        // Independent normal equations on unscaled residuals.
                        double slope=(weight*rhs-cross*target)/(weight*(squared+.25)-cross*cross);
                        double correction=h*(target/weight+slope*(signal-cross/weight));
                        double plain=Math.Max(2*r[25],r[27]+h*target/weight);
                        double linked=Math.Max(2*r[25],r[27]+correction);
                        if(!Near(r[30],plain)||!Near(r[31],linked))throw new Exception("Future cost");
                        e0+=residual*residual;
                        e1+=(plain-r[28])*(plain-r[28]);e2+=(linked-r[28])*(linked-r[28]);
                        seen++;
                        if(r[32]!=seen||!Near(e0/seen,r[33])||!Near(e1/seen,r[34])||
                           !Near(e2/seen,r[35]))throw new Exception("Paired estimates");
                    }
                    samples++;weight+=h*h;cross+=h*h*signal;target+=h*residual;squared+=h*h*signal*signal;rhs+=h*signal*residual;
                }
                if(r[8]==0)continue;
                double a=r[10],b=r[13],c=Math.Log(1+r[21],2);
                if(r[21]!=1+r[7]-r[6]||r[9]!=n)throw new Exception("Pressure clock");
                if(n>0){
                    double s=xx-x*x/n+.25,t=zz-z*z/n+.25,u=xz-x*z/n;
                    double v=xy-x*y/n,w=zy-z*y/n;
                    double det=s*t-u*u;
                    double estimate=y/n+((v*t-w*u)*(a-x/n)+(w*s-v*u)*(c-z/n))/det;
                    double pred=Math.Max(0,Math.Min(1,estimate));
                    sum+=(pred-b)*(pred-b);
                    if(!Near(r[22],pred)||!Near(r[23],sum/n))throw new Exception("Later pressure evidence");
                    if(Math.Abs(pred-b)<Math.Abs(r[12]-b)-1e-8)lower++;
                    if(Math.Abs(pred-b)>Math.Abs(r[12]-b)+1e-8)higher++;
                }
                n++;x+=a;y+=b;z+=c;xx+=a*a;zz+=c*c;xy+=a*b;zy+=c*b;xz+=a*c;
            }
            Check(noLoadLower+noLoadHigher>0,
                "Basıncın kesilmesi yalnız bir olasılık, ağırlığı önceki sonuçlardan öğreniliyor");
            Check(priorUpdates>0&&up>0&&down>0,
                "Hareketli dalda düzeltmenin payı, yalnız önceki farklı tahminlerin hatasıyla iki yönde de değişiyor");
            Check(one>0&&changed>0,
                "Hareketli dalda son adımın sinyal sayısı kesinleşirse tahmin ölçümle uyuşuyor");
            Check(shortened>0&&resolved>0,
                "Röle hesabı yalnız son tarihe kadar bilinen atımları değiştiriyor ve aynı örneklerde ölçülüyor");
            Check(seen>0,"Beklenen basınç ile sinyal maliyeti arasındaki bağ, yalnız biten örneklerle ayrı hesapta doğrulandı");
            Check(lower>0&&higher>0,"Aynı düşüşte teslim anının katkısı önceki örneklerden öğreniliyor, iki yöndeki hatalar da sayılıyor");
            var memory=new PlantarAfferents.PressureMemory();
            var load=new double[PlantarAfferents.Pads];
            SetDigitLoad(load,0,0,.5);
            for(int i=0;i<80;i++){
                double span=i%2==0?1:16;
                memory.Open(i,i,1,0,load,load,span);
                var p=memory.Pending.Value;
                if(i>10&&(i%2==0?p.Timed<.95:p.Timed>.05))throw new Exception("Identical pressure");
                memory.Resolve(i%2==0?load:new double[PlantarAfferents.Pads],0);
            }
            Check(memory.TimedMse<memory.ForecastMse,"Düşüş aynı kalırken önceki ölçüm aralığı yükün sürmesini ayırt edebiliyor");
            bool invalid=false;
            try{memory.Open(1,1,1,0,load,load,double.NaN);}catch(ArgumentOutOfRangeException){invalid=true;}
            Check(invalid&&!memory.Pending.HasValue,"Geçersiz süre tahmin açmıyor");
        }
        static void NextPressureChecks(){
            PressureClockChecks();
            var load=new double[PlantarAfferents.Pads];
            var before=new double[PlantarAfferents.Pads];
            SetDigitLoad(before,1,1,.8);SetDigitLoad(load,1,1,.2);
            SetDigitLoad(before,1,2,.4);SetDigitLoad(load,1,2,.4);
            var pair=new PlantarAfferents.PressureMemory();
            pair.Open(1,2,96,0,before,load);
            SetDigitLoad(load,1,2,0);SetDigitLoad(load,0,2,1);
            pair.Resolve(load,0);
            Check(pair.Last.Value.Mask==96&&Near(pair.Last.Value.Drop,.375)&&
                pair.Last.Value.Observed==.5&&pair.Compared==0,
                "Aynı anda ateşleyen iki parmağın sonraki yükü tek örnek, karşı ayak karışmıyor");
            pair.Open(3,3,32,1,before,load);
            Check(pair.Pending.Value.Examples==0,"Nokta ölçümü aralık ortalamasını eğitmiyor");
            pair.Resolve(load,2);pair.Open(4,4,32,1,before,load);
            Check(pair.Pending.Value.Examples==0,"Aralık genişliği değişince eksik sonuç sıfır sayılmıyor");
            pair.Interrupt();pair.Open(5,5,32,0,before,load);
            Check(pair.Pending.Value.Examples==1&&pair.Pending.Value.Forecast==.5,
                "Kesintiden önceki doğrulanmış parmak bilgisi kalıyor, yarım tahmin atılıyor");
            var pads=new PlantarAfferents(true);
            var right=pads.Persistence(1);
            Array.Clear(load,0,load.Length);pads.Observe(0,load);
            int t=0;
            while(!right.Pending.HasValue&&t<300){
                t+=5;SetDigitLoad(load,1,3,t>40?1:0);
                pads.Observe(t*.001,load);
            }
            if(!right.Pending.HasValue||right.Pending.Value.Mask!=128)throw new Exception("Right foot pulse");
            SetDigitLoad(load,1,3,0);
            pads.Observe(t*.001,load);pads.Observe(t*.001,load);
            Check(right.Pending.HasValue&&!right.Last.HasValue&&!pads.Persistence(0).Pending.HasValue,
                "Aynı andaki düzeltme ve ara değerler sonraki ölçüm yerine geçmiyor");
            pads.Observe((t+5)*.001,load);
            Check(!right.Pending.HasValue&&right.Last.Value.Observed==0,
                "Sonraki ölçüm sağ ayaktaki basıncın bittiğini doğruluyor");
            double xx=0,xy=0,x=0,y=0;
            int n=0,samples=0,absent=0;
            foreach(var r in NextPressureRows()){
                if(r[3]==1){xx=xy=x=y=0;n=0;}
                if(r[8]==0){absent++;continue;}
                if(!Near(r[9],n)||r[10]<0||r[10]>1||r[13]<0||r[13]>1)throw new Exception("Next input");
                if(n>0){
                    double mean=y/n,estimate=mean+(r[10]-x/n)*(xy-x*y/n)/(.25+xx-x*x/n);
                    if(!Near(r[11],mean)||!Near(r[12],Math.Max(0,Math.Min(1,estimate))))
                        throw new Exception("Earlier pairs");
                }
                n++;samples++;xx+=r[10]*r[10];xy+=r[10]*r[13];x+=r[10];y+=r[13];
            }
            Check(samples>0&&absent>0,"Basınç tahmini yalnız önceki örneklerden öğreniyor, yükü biten parmak için örnek uydurmuyor");
        }
        static void ContactEnergyChecks(){
            SlipQuadrature();
            SlipLimits();
            SlipSignals();
            ShearIntegration();
            ShearLimits();
            ShearSignals();
            ShearPhase();
            ShearPairs();
            WaveQuadrature();
            WaveBoundaries();
            WaveSpeed(true);
            WaveSpeed(false);
            WaveRepeats();
            RollMechanics();
            RollStudy();
            BandLimits();
            BandQuadrature();
            BandStudy();
            RelayOrderChecks();
            SiteDiversityChecks();
            FibreDelayChecks();
            RecontactChecks();
            RefillPowerChecks();
            RoundEntryChecks();
            TwoFootSupplyChecks();
            DrivenSlipChecks();
            FullPadChecks();
            FootTransmissionChecks();
            QuietTransmissionChecks();
            UnloadedTransmissionChecks();
            NextPressureChecks();
            int cases=0;
            foreach(double ratio in new[]{.125,1.0,12.0})foreach(double e in new[]{0,.25,.5,.99,1})
            foreach(double v in new[]{0,.32})foreach(double drift in new[]{-.61,.28}){
                var c=new HeatWaterBalance.YieldingContact(v,drift,ratio,e,.01025,.25,2);
                double initial=.5*v*v*ratio/(1+ratio);
                double loss=0,returned=0;
                foreach(double t in new[]{0,.003,c.Compression,(c.Compression+c.Duration)*.5,c.Duration,.2}){
                    var m=c.At(t);var w=c.EnergyAt(t);
                    double speed=m.BodyMps-m.SupportMps;
                    double released=Math.Max(0,c.MaxDeflection-m.DeflectionM);
                    double elastic=t<c.Compression?.5*m.ForcePerKg*m.DeflectionM*e*e:
                        .5*m.ForcePerKg*(m.DeflectionM-c.Residual);
                    if(!Near(w.RelativeJ,.5*ratio/(1+ratio)*speed*speed)||
                        !Near(w.ElasticJ,elastic)||!Near(w.RelativeJ+w.ElasticJ+w.Loss.EnergyJ,initial)||
                        !Near(w.Loss.HeatJ+w.Loss.OtherJ,w.Loss.EnergyJ)||
                        !Near(w.Loss.CoolingEquivalentMg*2,w.Loss.HeatJ)||
                        w.Loss.EnergyJ<loss||w.ReturnedJ<returned||
                        !Near(w.ReturnedJ,t<c.Compression?0:.5*(c.Peak+m.ForcePerKg)*released))
                        throw new Exception("Contact work");
                    loss=w.Loss.EnergyJ;returned=w.ReturnedJ;
                }
                if(!Near(loss,c.Impact.Dissipation.EnergyJ)||!Near(returned,initial*e*e))
                    throw new Exception("Final work");
                cases++;
            }
            Check(cases==60,"Hareketli dalda sıkışma ve geri açılma boyunca bağıl enerji, esnek pay ve kayıp dengede");
            int invalid=0;
            var still=new HeatWaterBalance.YieldingContact(0,0,1,0,.01,0,2);
            foreach(double t in new[]{-.1,double.NaN,double.NegativeInfinity,double.PositiveInfinity})
                try{still.EnergyAt(t);}catch(ArgumentOutOfRangeException){invalid++;}
            Check(invalid==4,"Temas öncesi veya belirsiz zaman için enerji uydurulmuyor");
            int n=0,early=0,late=0;
            foreach(var r in ContactEnergyRows()){
                if(!Near(r[8]+r[9]+r[11],.25*r[1]*r[1])||
                   !Near(r[18]+.75*r[17],r[16]*ReserveUnit)||
                   !Near(r[19],r[17]+r[18]-2*r[20])||
                   !Near(r[20]+r[21],.1875*r[17])||!Near(r[22],.125*r[17]-r[20]))
                    throw new Exception("Contact timeline");
                if(r[15]>0&&r[9]>0)early++;
                if(r[15]>0&&r[7]>0)late++;
                n++;
            }
            Check(n>0&&early>0&&late>0,"Aynı saatte esnek yük varken ve ayrıldıktan sonra gelen atımların enerji, ısı ve su hesabı kapanıyor");
        }
        static void ContactPhaseChecks(){
            ContactEnergyChecks();
            TissueFilterChecks();
            var c=new HeatWaterBalance.YieldingContact(.31,-.15,1,.5,.01025,.25,2);
            Check(c.SampleLoad(-1,0)==0&&Near(c.SampleLoad(-.003,.001),c.MeanLoad(0,.001)/4)&&
                Near(c.SampleLoad(-.1,.1)*.2,c.Impact.ImpulsePerKg),
                "İlk temastan önceki süre ortalamaya giriyor ve toplam itki değişmiyor");
            int invalid=0;
            foreach(double x in new[]{double.NaN,double.NegativeInfinity,.001,.1})
                try{c.SampleLoad(x,.001);}catch(ArgumentOutOfRangeException){invalid++;}
            Check(invalid==4,"Boş, ters ve sonlu olmayan ölçüm aralıkları reddediliyor");
            int crossing=0,edge=0,missing=0,different=0;
            foreach(var r in ContactPhaseRows()){
                if(r[5]+r[6]+r[7]+r[8]!=8||r[9]>r[10]||(r[8]==8)!=(r[10]==0)||
                    (r[7]>0)!=(r[11]>0)||r[12]>r[13]||r[14]>r[15]||r[16]>r[17]||
                    !Near(r[14],-10*r[17])||!Near(r[15],-10*r[16]))throw new Exception("Sampling phase");
                if(r[5]>0&&r[7]>0)crossing++;
                if(r[6]>0)edge++;
                if(r[8]>0)missing++;
                if(r[12]<r[13])different++;
            }
            Check(crossing>0&&edge>0&&missing>0&&different>0,
                "Aynı temasın sekiz örnekleme fazında yük, ayrılma, atımsızlık ve enerji ayrı izleniyor");
        }
        static void SignalTimeChecks(){
            ContactPhaseChecks();
            var c=new HeatWaterBalance.YieldingContact(.3,-.15,1,.5,.012,.25,2);
            var peak=c.At(c.Compression);var end=c.At(c.Duration);var later=c.At(.020);
            Check(Near(peak.ForcePerKg,c.Peak)&&Near(peak.BodyMps,peak.SupportMps)&&!peak.LoadingEnded&&
                end.LoadingEnded&&end.ForcePerKg==0&&end.ClearanceM==0&&
                Near(later.ClearanceM,.0003)&&Near(later.BodyM-later.SupportM,c.Residual-.0003),
                "İki kütlenin konum farkı, yük kalkınca arada açılan boşluktan ayrılıyor");
            int count=0;
            foreach(double m in new[]{.25,1.0,4.0})foreach(double e in new[]{0.0,.25,.5,1.0}){
                var x=new HeatWaterBalance.YieldingContact(.35,-.1,m,e,.01025,.25,2);
                for(int i=0;i<=200;i++){
                    double t=i*.00015;var z=x.At(t);
                    if(!Near(z.BodyM+m*z.SupportM,(.35-.1*(1+m))*t)||
                        !Near(z.BodyMps+m*z.SupportMps,.35-.1*(1+m))||
                        !Near(z.BodyM-z.SupportM,z.DeflectionM-z.ClearanceM)||
                        !Near(z.BodyMps,.25-(t==0?0:t*x.MeanLoad(0,t)))||
                        z.ForcePerKg<0||z.ClearanceM<0||
                        (z.LoadingEnded&&(z.ForcePerKg!=0||!Near(z.BodyMps,x.Impact.FinalMps)||
                         !Near(z.SupportMps,x.Impact.SupportFinalMps))))throw new Exception("Momentum or clearance");
                    count++;
                }
            }
            Check(count==2412,"Üç kütle oranında dal ve ayak hareketi, temasın iki tarafında da momentumla uyumlu");
            int invalid=0;
            foreach(double t in new[]{-.1,double.NaN,double.PositiveInfinity})
                try{c.At(t);}catch(ArgumentOutOfRangeException){invalid++;}
            Check(invalid==3,"Geçersiz temas zamanı durgunluk ölçümü sayılmıyor");
            int early=0,late=0,missing=0;
            var rows=SignalTimeRows();
            foreach(var r in rows){
                if(r[18]>r[17]||r[18]<0)throw new Exception("Tail charge");
                if(r[5]>0&&r[6]!=r[5]+3)throw new Exception("Transit");
                if(r[7]==0){missing++;continue;}
                if(r[5]<=0||r[7]<r[6])throw new Exception("Signal order");
                if(r[7]<r[4]){
                    early++;
                    if(r[10]<=0||r[16]!=0)throw new Exception("Missing load");
                }else{
                    late++;
                    if(r[10]!=0||!Near(r[16],r[2]*r[3]*(r[7]-r[4])))throw new Exception("Delayed signal");
                }
            }
            Check(rows.Length==28620&&early>0&&late>0&&missing==590,
                "Sinyal ulaşırken yük sürebiliyor, kalkmış olabiliyor veya hiç artış atımı oluşmayabiliyor");
        }
        static void YieldingChecks(){
            SignalTimeChecks();
            var c=new HeatWaterBalance.YieldingContact(.3,-.15,1,.5,.012,.25,2);
            Check(Near(c.Impact.FinalMps,-.075)&&Near(c.Impact.SupportFinalMps,.075)&&
                Near(c.MaxDeflection,.0072/Math.PI)&&Near(c.Residual,.75*c.MaxDeflection)&&
                Near(c.Centroid,.006+.012/Math.PI)&&Near(.5*c.Peak*c.Residual,.016875),
                "İki farklı eğimli yük eğrisinde çevrim alanı hız farkından hesaplanan enerji kaybına eşit");
            int bins=0;
            foreach(double e in new[]{0.0,.25,.5,.9,1.0})foreach(double ratio in new[]{.25,1.0,4.0}){
                var x=new HeatWaterBalance.YieldingContact(.35,-.1,ratio,e,.01025,.25,2);
                double loaded=x.MeanLoad(0,x.Compression)*x.Compression;
                if(!Near(loaded,.35*ratio/(1+ratio))||x.MeanLoad(x.Duration,x.Duration+.001)!=0||
                    !Near(x.MeanLoad(0,.1)*.1,x.Impact.ImpulsePerKg)||
                    !Near(.5*x.Peak*x.Residual,x.Impact.Dissipation.EnergyJ))throw new Exception("Branch work");
                foreach(double step in new[]{.00017,.001,.0047,.016,.051}){
                    double total=0;
                    for(double t=0;t<x.Duration;t+=step){
                        double force=x.MeanLoad(t,t+step);
                        if(force<0||force>x.Peak||e==1&&!Near(force,x.Impact.MeanLoad(x.Duration,t,t+step)))
                            throw new Exception("Force shape");
                        total+=force*step;
                    }
                    if(!Near(total,x.Impact.ImpulsePerKg))throw new Exception("Bin impulse");
                    bins++;
                }
            }
            Check(bins==75,"Temas tepesini ve bitişini kesen 75 örneklemede toplam itki aynı kalıyor");
            int invalid=0;
            foreach(double d in new[]{0.0,-.01,double.NaN,double.PositiveInfinity})
                try{new HeatWaterBalance.YieldingContact(.3,0,1,.5,d,0,2);}
                catch(ArgumentOutOfRangeException){invalid++;}
            try{c.MeanLoad(.005,.005);}catch(ArgumentOutOfRangeException){invalid++;}
            var still=new HeatWaterBalance.YieldingContact(0,-.1,1,0,.01,1,2);
            Check(invalid==5&&still.MeanLoad(0,.01)==0&&still.Residual==0,
                "Geçersiz süreler reddediliyor, bağıl hız sıfırken temas yükü oluşmuyor");
            var rows=YieldingRows();int elastic=0,timing=0,demand=0;
            foreach(var r in rows){
                if(r[2]==1){
                    for(int i=12;i<22;i+=2)if(!Near(r[i],r[i+1]))throw new Exception("Elastic control");
                    elastic++;
                }else{
                    if(r[12]!=r[13])timing++;
                    if(r[14]!=r[15])demand++;
                }
            }
            Check(rows.Length==28620&&elastic==9540&&timing>0&&demand>0,
                "Aynı itki ve tepede yükün zamana dağılımı ilk atımı ve enerji talebini değiştirebiliyor");
        }
        static void FourthChecks(){
            YieldingChecks();
            RecoveryCostChecks();
            var rows=FourthRows();int fixedYes=0,fixedNo=0,uncertain=0;
            foreach(var r in rows){
                if(r[16]>r[18]||r[18]>r[17]||r[18]!=3*r[12]+.5*r[15])throw new Exception("Fourth cost");
                if(r[6]>0&&r[6]<20)continue;
                if((r[6]==20)!=(r[9]==1))throw new Exception("First pulse");
                if(r[7]!=0)fixedYes++;
                else if(r[8]==0)fixedNo++;
                else uncertain++;
            }
            Check(rows.Length==28620&&fixedYes==1890&&fixedNo==18890&&uncertain==0,
                "Hareketli dalın iki hız sınırında dördüncü adımdaki atımlar ve üç maliyet kalemi hesaplanan aralıkta");
            int divergent=0;
            foreach(int foot in new[]{0,1})foreach(double next in new[]{0.0,1.0}){
                var p=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
                int pad=foot*GripMemory.Pads;p.Observe(0,input);
                for(int t=1;t<=17;t++){
                    input[pad]=input[pad+1]=.4;p.Observe(t*.001,input);
                }
                var e=p.FourthStep(foot).Value;
                if(e.RequiredRising!=0||e.PossibleRising!=1)throw new Exception("Load dependent");
                for(int t=18;t<=21;t++){
                    input[pad]=input[pad+1]=t==18?next:0;
                    p.Observe(t*.001,input);
                    if(p.RisingFoot(t,foot).RelayPulses!=(t==21?next:0))throw new Exception("Future pressure");
                }
                divergent++;
            }
            Check(divergent==4,"Aynı iki temas noktasında yeni basınç ilk artış atımını her iki ayakta da değiştirebiliyor");
            var hit=HeatWaterBalance.FreeCapture.Impact(.3,-.15,1,0,.25,2);
            int sure=0,quiet=0;
            foreach(int d in new[]{0,16,32}){
                var p=new PlantarAfferents();var x=new double[PlantarAfferents.Pads];
                for(int t=0;t<=250;t+=125)p.Observe(.001*t,x);
                for(int t=251;t<=411;t++){
                    int k=t-270;
                    SetDigitLoad(x,0,0,PulseLevel(hit,8,k,1,false)/40);
                    SetDigitLoad(x,1,0,d==0?0:PulseLevel(hit,d,k+(d==16?2:0),1,false)/40);
                    p.Observe(.001*t,x);
                    if(t==286){
                        var q=p.ProjectWithBounds().Value;
                        if(d==16&&q.Fourth.Value.RequiredRising==1&&q.ByEnd==1&&!q.LaterSupport.HasValue)sure++;
                        if(d==0&&q.Fourth.Value.PossibleRising==0&&!q.ByEnd.HasValue)quiet++;
                    }
                    if(t==407&&d==0&&p.ProjectWithBounds().Value.ByEnd!=0)throw new Exception("Last four");
                    if(t==408&&d==0&&p.ProjectWithBounds().Value.Fourth.HasValue)throw new Exception("Deadline");
                }
                if(p.Opposite.Completed!=1)throw new Exception("Read without learning");
            }
            Check(sure==1&&quiet==1,"Kesin dördüncü adım ile kalan geçmiş ayrılıyor, 125 ms sonrası hesaba katılmıyor");
            var two=new PlantarAfferents();var pair=new double[PlantarAfferents.Pads];
            for(int t=0;t<=250;t+=125)two.Observe(.001*t,pair);
            for(int t=251;t<=287;t++){
                SetDigitLoad(pair,0,0,PulseLevel(hit,8,t-270,1,false)/40);
                if(t>270)pair[12]=pair[13]=.4;
                two.Observe(.001*t,pair);
            }
            var bound=two.ProjectWithBounds().Value;
            Check(bound.Fourth.Value.RequiredRising==0&&bound.Fourth.Value.PossibleRising==1&&
                bound.ByEnd==null&&bound.LaterSupport==0&&CareReading.UpcomingLine(two).Contains("yeni basınca bağlı"),
                "Sıradaki basınca bağlı yanıt öğrenilmiş veya kesin bir olay gibi gösterilmiyor");
            var clear=new PlantarAfferents();bool invalid=false;
            try{clear.FourthStep(-1);}catch(ArgumentOutOfRangeException){invalid=true;}
            Check(invalid&&!clear.FourthStep(0).HasValue&&!clear.ProjectWithBounds().HasValue,
                "Başlamamış bir ölçüm kesin sessizlik sayılmıyor, geçersiz ayak reddediliyor");
        }
        static void CommittedChecks(){
            FourthChecks();
            var rows=CommittedRows();int resolved=0,unknown=0,n=0;double old=0,current=0;
            for(int i=0;i<rows.Length/2;i++){
                var r=rows[i];
                for(int j=1;j<r.Length;j++)if(!Near(r[j],rows[i+rows.Length/2][j]))throw new Exception("Projection side");
                if(r[5]<0)continue;
                if(r[8]>0){
                    if(r[10]!=1||r[9]!=-1||r[4]!=r[2]+r[8])throw new Exception("First pulse");
                    if(r[11]==0)resolved++;
                }
                if(r[10]<0&&r[9]==0)unknown++;
                if(r[2]==124&&(r[10]!=0||r[9]!=-1))throw new Exception("Final quiet tick");
                if(r[2]!=19||r[6]<0||r[10]<0)continue;
                int y=r[4]>0?1:0;n++;
                old+=(r[6]-y)*(r[6]-y);current+=(r[10]-y)*(r[10]-y);
            }
            Check(rows.Length==1792&&resolved>0&&unknown>0,
                "Kopyadaki iletkenlik yeni varış olmadan da atım üretebiliyor, örneksiz kalan süre açık bırakılıyor");
            Check(n==46&&Math.Abs(old/n-.234828622327)<1e-10&&Math.Abs(current/n-.007343624806)<1e-10,
                "19. ms sonrasında iki hesabın da öngörü verdiği aynı örnekler puanlanıyor");
            var p=new PlantarAfferents();var input=new double[PlantarAfferents.Pads];
            p.Observe(0,input);p.Observe(.002,input);
            bool early=!p.Committed(0,1).HasValue,invalid=false;
            try{p.Committed(0,PlantarAfferents.DelayMs+1);}catch(ArgumentOutOfRangeException){invalid=true;}
            p.Observe(.003,input);var last=p.Committed(1,1);
            p.Clear();
            Check(early&&invalid&&last.HasValue&&last.Value.Pulses==0&&!p.Committed(0,1).HasValue,
                "Eksik geçmiş, gecikmenin ötesi ve kesinti aynı sinyal penceresi sayılmıyor");
            int checkedFeet=0;
            for(int lead=0;lead<2;lead++){
                var a=new PlantarAfferents();var b=new PlantarAfferents();
                var x=new double[PlantarAfferents.Pads];var y=new double[PlantarAfferents.Pads];
                a.Observe(0,x);b.Observe(0,y);
                for(int t=1;t<=300;t++){
                    double value=t<=250?0:.46;
                    SetDigitLoad(x,lead,1,value);SetDigitLoad(x,lead,3,value);
                    Array.Copy(x,y,x.Length);
                    a.Observe(.001*t,x);b.Observe(.001*t,y);
                }
                var prefix=a.Committed(lead,3).Value;
                for(int i=0;i<500;i++)a.Committed(lead,3);
                Array.Clear(y,0,y.Length);int fired=0,arrivals=0;
                for(int dt=1;dt<=3;dt++){
                    int t=300+dt;a.Observe(.001*t,x);b.Observe(.001*t,y);
                    for(int c=0;c<3;c++){
                        var m=a.RawFoot(t,lead,c);var k=b.RawFoot(t,lead,c);
                        if(m.Arrivals!=k.Arrivals||m.RelayPulses!=k.RelayPulses)throw new Exception("New pressure");
                        arrivals+=m.Arrivals;fired+=m.RelayPulses;
                    }
                }
                if(prefix.Arrivals!=arrivals||prefix.Pulses!=fired)throw new Exception("Prefix mismatch");
                checkedFeet++;
            }
            Check(checkedFeet==2,"Basınç bir anda kesilse de sürse de kopyayı tekrar okumak ilk üç adımı değiştirmiyor");
            // First possible divergence. The tonic sensor in the first
            // pad emits at tick 15 in just one continuation. Its effect
            // reaches the relay at 18, one tick beyond the projection.
            int cases=0;
            foreach(double final in new[]{.42,1.0}){
                p=new PlantarAfferents();input=new double[PlantarAfferents.Pads];
                input[0]=.42;input[1]=.245;input[2]=.235;
                for(int t=0;t<=14;t++)p.Observe(.001*t,input);
                var fixedPart=p.Committed(0,3).Value;
                input[0]=final;
                for(int t=15;t<=18;t++)p.Observe(.001*t,input);
                int extra=final==1?1:0;
                var end=p.RawFoot(18,0,0);
                if(fixedPart.Arrivals==2&&fixedPart.Pulses==0&&p.RawFoot(15,0,0).Emitted==extra&&
                    end.Arrivals==extra&&end.RelayPulses==extra)cases++;
            }
            Check(cases==2,"Aynı ilk üç adımın ardından basınç değişimi dördüncü adımda tonik röleyi ayırabiliyor");
        }
        static void UpcomingChecks(){
            CommittedChecks();
            var rows=UpcomingRows();
            int[] scored=new int[7];double[] losses=new double[7];
            for(int i=0;i<rows.Length/2;i++){
                var r=rows[i];
                for(int j=1;j<r.Length;j++)if(!Near(r[j],rows[i+rows.Length/2][j]))throw new Exception("Asymmetric");
                if(r[5]<=0){
                    if(r[7]!=-1||r[8]!=-1)throw new Exception("Invented evidence");
                    continue;
                }
                if(r[7]>r[8]||r[6]!=Math.Min(125-r[2],3)||r[9]*2>r[11])throw new Exception("Deadline");
                scored[i%7]++;
                double error=r[7]-(r[4]>0&&r[4]<=r[2]+r[6]?1:0);
                losses[i%7]+=error*error;
            }
            Check(rows.Length==1792&&scored[0]==126&&scored[1]==94&&scored[3]==47&&scored[6]==15&&
                Math.Abs(losses[2]/scored[2]-.011492572172)<1e-10,
                "İlk yanıt öncesinde iki ayağın ileriye dönük olasılıkları aynı, sıfır destek ile tamamlanmış sessizlik ayrı");
            var p=new PlantarAfferents();var m=p.Opposite;
            for(int i=0;i<250;i++)m.Tick(0,0);
            m.TickDelivered(1,0,true,-1,2,2);
            bool before=!m.Upcoming().HasValue;m.Tick(0,0);m.Tick(0,0);
            Check(before&&m.Upcoming().Value.Support==0&&CareReading.UpcomingLine(p).Contains("Benzer geçmiş yok"),
                "İlk paketin sonundan önce tahmin açılmıyor, örneksiz durumda yüzde gösterilmiyor");
            for(int i=3;i<=125;i++)m.Tick(0,0);
            for(int i=0;i<250;i++)m.Tick(0,0);
            m.Tick(1,0,true,-1,2);
            for(int i=0;i<124;i++)m.Tick(0,0);
            for(int i=0;i<1000;i++)CareReading.UpcomingLine(p);
            var last=m.Upcoming().Value;
            Check(last.Support==1&&last.NearMs==1&&Near(last.Near.Value,1.0/3)&&last.ByEnd==last.Near&&
                m.Completed==1&&CareReading.UpcomingLine(p).Contains("Sonraki 1 ms"),
                "Son adımda iki süre aynı, paneli bin kez okumak ne öğrenmeyi ne zamanı ilerletiyor");
            m.Interrupt();
            Check(!m.Upcoming().HasValue&&CareReading.UpcomingLine(p)==""&&!p.DueFromQueue(0,1).HasValue,
                "Kesintiden önceki açık tahmin kapanıyor, eksik sinyal geçmişi sıfır sayılmıyor");
        }
        static void ReceiptChecks(){
            UpcomingChecks();
            var rows=ReceiptRows();int boundary=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];int step=(int)r[0];
                if(r[8]!=(step-(int)r[3]%step)%step||r[9]!=(r[7]<=r[8]?1:0))
                    throw new Exception("Receipt phase");
                if(r[7]==r[8])boundary++;
                if(r[9]==1&&(r[12]>=0||r[13]>=0||r[17]!=0))throw new Exception("Past response");
                if(r[17]>r[16]||r[17]!=r[19]+2*r[20]+.5*r[21]||r[20]!=r[18]+r[19])
                    throw new Exception("Receipt work");
                if(r[1]==1)for(int j=2;j<r.Length;j++)
                    if(!Near(r[j],rows[i-128][j]))throw new Exception("Receipt side");
            }
            Check(rows.Length==1280&&boundary>0&&rows[127][14]==126&&rows[895][14]==66&&
                rows[1151][14]==36&&rows[1151][15]==90,
                "Paketin sonunda ulaşmış yanıt geleceğe ait bir başarı sayılmıyor, ayaklar yer değiştirince sonuç korunuyor");
            var m=new ToeSequence.AcrossFeet();
            foreach(int delay in new[]{2,0,125}){
                for(int t=0;t<250;t++)m.Tick(0,0);
                m.TickDelivered(1,0,true,-1,2,2);
                for(int t=1;t<=125;t++)m.Tick(0,t==delay?1:0);
                var r=m.LastReceipt.Value;
                if(delay==0&&(r.Surviving!=0||!Near(r.Conditional,.25)))throw new Exception("No survivors");
            }
            var last=m.LastReceipt.Value;
            Check(m.AlreadySeen==1&&m.FutureScored==2&&last.Prior==2&&last.Surviving==1&&
                Near(last.Conditional,(122.0+4)/(123*9)),
                "Tam sessiz pencere sonraki karşılaştırmada kalıyor, son milisaniyedeki yanıt yalnız son vadeyi etkiliyor");
            for(int t=0;t<250;t++)m.Tick(0,0);
            m.TickDelivered(1,0,true,-1,2,124);m.Tick(0,1);m.Interrupt();
            Check(!m.LastReceipt.HasValue&&m.AlreadySeen==1&&m.FutureScored==2,
                "Kesilen pencere paketteki yanıtı veya süre hatasını güncellemiyor");
            var p=new PlantarAfferents();var zero=new double[PlantarAfferents.Pads];
            p.Observe(0,zero);p.Observe(.125,zero);
            bool invalid=false;
            try{HeatWaterBalance.RemainingDemand(p,p.Generation,0,0,126);}
            catch(ArgumentOutOfRangeException){invalid=true;}
            Check(invalid&&HeatWaterBalance.RemainingDemand(p,p.Generation,0,0,125).Value.Cost(1,2,.5)==0&&
                !HeatWaterBalance.RemainingDemand(p,p.Generation,1,0,2).HasValue,
                "Duyusal maliyet hesabında ilk son tarih korunuyor, eksik zaman aralığı tamamlanmış sayılmıyor");
        }
        static void DeliveryChecks(){
            ReceiptChecks();
            var rows=DeliveryRows();int alias=0,shortLost=0;
            foreach(var r in rows){
                if(r[8]+r[9]>1||r[12]!=r[13]||!Near(r[16],r[5]==2?1:r[0]))throw new Exception("Packet summary");
                if(r[5]>0&&(!Near(r[6],.15)||!Near(r[7],.15)||r[17]!=0||r[18]!=250))
                    throw new Exception("Load not conserved");
                if(r[5]==0&&r[0]==16&&r[6]==0)shortLost++;
                if(r[5]==1&&r[11]==0)alias++;
                if(r[5]!=2)continue;
                int expected=r[3]==16?(r[4]==0?6:4):(r[4]==0?20:8);
                if(r[8]!=1||r[11]!=expected||r[12]!=6||r[14]!=2||r[15]!=19)throw new Exception("Packet timing");
            }
            Check(rows.Length==2376&&shortLost==72&&alias>0,
                "Aralık ortalaması itmeyi koruyor, kısa yükün zamanlamasını yalnız ayrı ölçümler taşıyor");
            var p=new PlantarAfferents();var zero=new double[PlantarAfferents.Pads];p.Observe(0,zero);
            var late=new PlantarAfferents();late.Observe(1e9,zero);
            for(int j=0;j<250;j++)if(!late.ObserveBins(0,j,1,new[]{zero}))throw new Exception("Clock origin");
            Check(late.ElapsedMs==250&&late.SamplingAt(1e9+.25).Value.WidestMs==1,
                "Büyük saat başlangıcında da paket genişliği tam milisaniye olarak kalıyor");
            var input=new double[PlantarAfferents.Pads];input[0]=1;
            var bad=new double[PlantarAfferents.Pads];bad[0]=double.NaN;
            if(p.ObserveBins(0,0,1,new[]{input,bad})||p.ElapsedMs!=0||p.Strain(0)!=0||
                p.ObserveBins(0,0,0,new[]{input})||p.ObserveBins(0,0,63,new[]{input,input})||
                p.ObserveBins(0,1,1,new[]{input}))throw new Exception("Invalid delivery");
            bool ok=p.ObserveBins(0,0,125,new[]{input});double initial=p.Strain(0);
            Check(ok&&!p.ObserveBins(0,0,125,new[]{zero})&&p.ElapsedMs==125&&p.Strain(0)==initial&&
                p.ObserveBins(0,125,125,new[]{zero})&&p.SamplingAt(.25).Value.FromMeans==250,
                "Eksik sıra, bozuk son satır ve yinelenen paket doku veya zamanlamayı değiştirmiyor");
            p.Observe(.26,zero);
            if(p.Generation!=1||p.Ready(.26)||p.ObserveBins(0,0,1,new[]{zero}))throw new Exception("New stream");
            p.Observe(.385,zero);p.Observe(.510,zero);
            var before=p.SamplingAt(.510).Value;
            for(int t=1;t<=250;t++)p.Observe(.510+t*.001,zero);
            var after=p.SamplingAt(.760).Value;
            Check(before.FromMeans==0&&before.BetweenPoints==248&&Near(before.WidestMs,125)&&
                after.BetweenPoints==0&&Near(after.WidestMs,1)&&!p.SamplingAt(.9).HasValue,
                "Kaynak çözünürlüğü son 250 adımı izliyor, eski aralıklar pencereden çıkıyor");
            var hit=HeatWaterBalance.FreeCapture.Impact(.3,-.15,1,0,.25,2);
            Check(hit.SampleLoad(.008,-.020,0)==0&&Near(hit.SampleLoad(.008,-.004,.012)*.016,.15)&&
                Near(hit.SampleLoad(.008,-.004,.004)*.008,.075),
                "Temas öncesindeki yüksüz süre örnek ortalamasına katılıyor, itme bir kez sayılıyor");
        }
        static void TransitChecks(){
            DeliveryChecks();
            var rows=TransitRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                for(int k=1;k<16;k++)if(!Near(r[k],rows[i%128][k]))throw new Exception("Side asymmetry");
                if(r[5]!=(r[7]>0?1:0)||r[9]!=r[8]+r[7]||r[15]!=Math.Max(0,r[2]-2))
                    throw new Exception("Transit accounting");
            }
            Check(rows.Length==256&&rows[0][6]==6&&rows[1][6]==20&&rows[96][6]==4&&rows[97][6]==8,
                "İki yük aynı anda başlasa bile artış sinyalleri farklı zamanlarda iletilebiliyor");
            Check(rows[63][13]<rows[63][12]&&rows[96][13]>rows[96][12],
                "Önceki gecikme örüntüsü değişince yoldaki sinyale göre öğrenilmiş tahmin ilk dönüşte yanılabiliyor");
            var m=new ToeSequence.AcrossFeet();
            foreach(int x in new[]{-1,2,0,2}){
                for(int i=0;i<250;i++)m.Tick(0,0);
                m.Tick(1,0,false,-1,x==2?0:2);m.Tick(0,0,true,-1,x);
                for(int i=1;i<=125;i++)m.Tick(0,0,true,-1,3);
            }
            Check(m.TransitScored==1&&m.LastTransit==1&&Near(m.LastTransitTiming.Value.ByLead,1.0/9)&&
                Near(m.LastTransitTiming.Value.Pooled,1.0/16),
                "İlk örneğin sonunda sinyal bilgisi sabitleniyor, bilinmeyen bilgi sessiz örneklere eklenmiyor");
            for(int i=0;i<250;i++)m.Tick(0,0);
            m.Tick(8,0,true,-1,2);m.Tick(0,1);m.Interrupt();
            for(int i=0;i<250;i++)m.Tick(0,0);
            m.Tick(1,2,true,-1,2);
            Check(m.Bilateral==1&&m.Completed==4&&m.TransitScored==1&&!m.LastTransitTiming.HasValue,
                "Kesilen veya iki ayakta birlikte başlayan örnek yoldaki sinyalin zamanlama belleğini eğitmiyor");
            var edge=EntryPulseRows();int silent=0,fired=0;
            for(int i=0;i<edge.Length;i++){
                var r=edge[i];
                if(!Near(r[4],r[3]*.5)||!Near(r[5],r[3]*r[3]/16)||!Near(r[5],2*r[6])||
                    (r[8]==0)!=(r[9]==0))throw new Exception("Entry pulse");
                if(r[8]==0)silent++;else fired++;
            }
            Check(edge.Length==28620&&silent>0&&fired>0,
                "Değişen giriş hızında doku yük alırken artış hücresinin sessiz kalabildiği örnekler korunuyor");
        }
        static void PulseChecks(){
            TransitChecks();
            var rows=PulseRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                for(int j=0;j<2;j++){
                    var p=HeatWaterBalance.FreeCapture.Impact(r[3+j],-.15,1,r[1],.25,2);
                    double sum=0;
                    for(int t=0;t<36;t+=3)sum+=.003*p.MeanLoad(r[2]*.001,t*.001,(t+3)*.001);
                    if(!Near(sum,r[5+j])||!Near(sum,r[7+j]*2*r[2]*.001/Math.PI)||
                        !Near(r[9+j],r[11+j]*2)||!Near(r[9+j],.125*(1-r[1])*sum*r[3+j]))
                        throw new Exception("Resolved pulse");
                }
            }
            Check(rows.Length==42930,"Temas süresi değişse de üç milisaniyelik örneklerin integrali aynı itmeyi veriyor");
            var sample=PadPulseRows();double area=0;double[] peaks=new double[3];
            for(int i=0;i<sample.Length;i++){
                var r=sample[i];area+=.001*r[2];
                if(r[7]+r[8]+r[9]!=0||r[2]>40||r[2]<0)throw new Exception("Pad isolation");
                peaks[i/128]=Math.Max(peaks[i/128],r[3]);
                if(r[1]==128){if(!Near(area,.15))throw new Exception("Pad impulse");area=0;}
            }
            Check(sample.Length==384&&peaks[0]>peaks[1]&&peaks[1]>peaks[2]&&sample[127][5]>0,
                "Aynı itme farklı sürelere yayılınca parmak dokusunun en büyük gerinimi değişiyor");
            int invalid=0;var impact=HeatWaterBalance.FreeCapture.Impact(.3,-.15,1,0,.25,2);
            foreach(var r in new[]{new[]{0.0,0,1},new[]{.02,.1,.1},new[]{.02,-.1,.1},new[]{.02,0,double.NaN}}){
                try{impact.MeanLoad(r[0],r[1],r[2]);}catch(ArgumentOutOfRangeException){invalid++;}
            }
            Check(invalid==4&&impact.MeanLoad(.01,.01,.03)==0&&Near(impact.MeanLoad(.01,0,.03),5),
                "Yük bittiğinde kalan örnek süresi hesaba katılıyor, geçersiz zamanlar reddediliyor");
        }
        static void NormalReboundChecks(){
            PulseChecks();
            var rows=ReboundRows();int[] gains=new int[4],losses=new int[4];
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];int group=i/4770;
                for(int j=0;j<2;j++){
                    double w=r[3+j],v=r[5+j],u=r[7+j];
                    if(!Near(v+u,2*r[2]+w)||!Near(u-v,r[1]*w)||!Near(r[9+j]+r[11+j],-r[16+j])||
                        !Near(r[16+j],8*r[20+j])||!Near(r[16+j],(1-r[1]*r[1])*w*w*.25))
                        throw new Exception("Rebound balance");
                }
                if(group<4)continue;
                if(r[13]>0)gains[group-4]++;if(r[14]<0)losses[group-4]++;
            }
            Check(rows.Length==38160&&gains[0]+gains[1]==0&&gains[2]==40&&gains[3]==1190&&
                losses[0]==3820&&losses[1]==3600&&losses[2]==2960&&losses[3]==1230,
                "Aynı yaklaşmada temas sonrası ayrılma değişince gövdenin enerji değişimi de farklılaşabiliyor");
            var p=HeatWaterBalance.FreeCapture.Impact(.3,-.15,1,1,.25,2);
            Check(Near(p.FinalMps,-.15)&&Near(p.SupportFinalMps,.15)&&p.Dissipation.EnergyJ==0&&
                p.Dissipation.CoolingEquivalentMg==0,"Eşit kütleler tam esnek sınırda hız değiştiriyor, ısı veya su gideri oluşmuyor");
            int invalid=0;
            foreach(double e in new[]{-1.0,1.01,double.NaN}){
                try{HeatWaterBalance.FreeCapture.Impact(.3,0,2,e,.25,2);}
                catch(ArgumentOutOfRangeException){invalid++;}
            }
            var f=HeatWaterBalance.FreeCapture.Impact(.3,-.15,4,.5,.25,2);
            Check(invalid==3&&Near(f.FinalMps,-.21)&&Near(f.SupportFinalMps,-.06)&&Near(f.Dissipation.EnergyJ,.027),
                "Ağır desteğin geri hareketi ile iki cismin ayrılma hızı ayrı tutuluyor");
        }
        static void FreeCaptureChecks(){
            NormalReboundChecks();
            var rows=FreeCaptureRows();int[] gains=new int[3],losses=new int[3];
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];int group=i/4770;double u=r[2],m=r[1];
                for(int j=0;j<2;j++){
                    double initial=u+r[3+j],after=r[5+j];
                    if(!Near(initial+m*u,(1+m)*after)||!Near(r[7+j]+r[9+j],-r[14+j])||
                        !Near(r[7+j],.5*(after*after-initial*initial))||
                        !Near(r[9+j],.5*m*(after*after-u*u))||!Near(r[14+j],8*r[18+j]))
                        throw new Exception("Free capture balance");
                }
                if(group<3)continue;
                if(r[11]>0)gains[group-3]++;if(r[12]<0)losses[group-3]++;
                for(int j=14;j<20;j++)if(r[j]!=rows[i-14310][j])throw new Exception("Drift heat");
            }
            Check(rows.Length==28620&&gains[0]+gains[1]==0&&gains[2]==280&&
                losses[0]==4490&&losses[1]==3820&&losses[2]==2290,
                "Destek geri hareket edebildiğinde aynı yaklaşma hızı farklı enerji değişimleri veriyor");
            var p=HeatWaterBalance.FreeCapture.At(.3,-.15,1,.25,2);
            Check(Near(p.FinalMps,0)&&Near(p.BodyJ,-.01125)&&Near(p.SupportJ,-.01125)&&
                Near(p.Dissipation.HeatJ,.005625)&&Near(p.Dissipation.CoolingEquivalentMg,.0028125),
                "İki kütlenin enerji değişimi tek bir ısı ve soğutma eşdeğerine bağlanıyor");
            var large=HeatWaterBalance.FreeCapture.At(.3,-.3,1e15,.25,2);
            var fixedSpeed=HeatWaterBalance.MovingSupportWork.Range(300,300,-.3,1000,.25,2);
            bool invalid=false;try{HeatWaterBalance.FreeCapture.At(.3,0,0,.25,2);}
            catch(ArgumentOutOfRangeException){invalid=true;}
            Check(invalid&&Near(large.BodyJ,fixedSpeed.MinDeltaJ)&&Near(large.Dissipation.EnergyJ,fixedSpeed.Low.EnergyJ)&&
                Near(HeatWaterBalance.FreeCapture.PeakSpeed(-.3,1),.2),
                "Ağır destek sabit hız sınırına yaklaşıyor, sıfır kütle reddediliyor");
        }
        static void SupportWorkChecks(){
            FreeCaptureChecks();
            var rows=SupportWorkRows();int[] gains=new int[4],losses=new int[4];int peaks=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];int group=i/4770;
                if(r[6]>0)gains[group]++;if(r[7]<0)losses[group]++;
                if(r[8]>r[2]&&r[8]<r[3])peaks++;
                for(int j=0;j<=8;j++){
                    double speed=r[2]+(r[3]-r[2])*j/8,before=r[1]+speed;
                    double diff=(r[1]*r[1]-before*before)*.5;
                    if(diff<r[6]-1e-12||diff>r[7]+1e-12)throw new Exception("Ground frame bounds");
                }
                for(int j=9;j<=14;j++)if(r[j]!=rows[i%4770][j])throw new Exception("Frame heat");
            }
            Check(rows.Length==19080&&gains[0]==4770&&gains[1]==1190&&gains[2]+gains[3]==0&&
                losses[0]==0&&losses[1]==1230&&losses[2]+losses[3]==9540&&peaks==2350,
                "Hareketli dalın yaptığı iş ile kuşun bağıl hareketinden dağılan enerji ayrı kalıyor");
            var point=HeatWaterBalance.MovingSupportWork.Range(250,350,-.3,1000,.25,2);
            Check(Near(point.MaxDeltaJ,.045)&&Near(point.MinDeltaJ,.04375)&&Near(point.PeakSpeed,.3)&&
                Near(point.LowSupplyJ,.075)&&Near(point.HighSupplyJ,.105),
                "İlk yer hızı sıfırsa en yüksek enerji artışı iki hız sınırının arasında bulunabiliyor");
        }
        static void ClosingWorkChecks(){
            SupportWorkChecks();
            var rows=ClosingWorkRows();int low=0,high=0;
            foreach(var r in rows){
                if(r[14]>.04)high++;if(r[15]<.04)low++;
                if(r[14]>r[15])throw new Exception("Inverted work bounds");
                for(int i=14;i<16;i++)
                    if(!Near(r[i],r[i+2]+r[i+4])||!Near(r[i+2],2*r[i+6]))
                        throw new Exception("Closing energy partition");
            }
            Check(rows.Length==4770&&low==1170&&high==1740,
                "Hareketli destekle bağıl hız sınırları örnek enerji düzeyinin iki tarafına da uzanabiliyor");
            var point=HeatWaterBalance.ClosingWork.At(300,1000,.25,2);
            int rejected=0;
            foreach(var args in new[]{new[]{-1.0,1,1,1},new[]{1.0,0,1,1},new[]{1.0,1,1.1,1},new[]{1.0,1,1,0}}){
                try{HeatWaterBalance.ClosingWork.At(args[0],args[1],args[2],args[3]);}
                catch(ArgumentOutOfRangeException){rejected++;}
            }
            Check(rejected==4&&Near(point.EnergyJ,.045)&&Near(point.HeatJ,.01125)&&Near(point.CoolingEquivalentMg,.005625),
                "Varsayımsal ısı payı ve soğutma eşdeğeri ayrı hesaplanıyor");
        }
        static void DelayBoxChecks(){
            ClosingWorkChecks();
            var rows=DelayBoxRows();int[] totals=new int[6];int changed=0,shortCount=0,longCount=0;
            foreach(var r in rows){
                totals[(int)r[13]]++;
                if(r[12]!=r[13])changed++;
                if(r[24]>1e-8||r[25]<-1e-8||r[16]>r[20]+1e-8||r[17]<r[21]-1e-8)
                    throw new Exception("Discrete witness outside continuous bounds");
                if(r[13]!=3)continue;
                if(r[14]<=0||r[15]>10)throw new Exception("Uncertain time");
                if(r[9]==2)shortCount++;if(r[9]==8)longCount++;
            }
            Check(rows.Length==43200&&changed==0&&totals[0]==1200&&totals[1]==4380&&totals[2]==21780&&
                totals[3]==4770&&totals[4]==0&&totals[5]==11070,
                "Sürekli gecikme aralıkları ayrık örnekleri kapsıyor, bu geometride geçiş sınıfı korunuyor");
            Check(shortCount==2740&&longCount==2030,
                "Kesin geçişlerin tümü iki veya sekiz ms yaşındaki ölçümlerde kaldı");
        }
        static void MiddleGapChecks(){
            DelayBoxChecks();
            var rows=MiddleGapRows();
            int feasible=0,broader=0,changed=0,kept=0,widerSpeed=0;
            foreach(var r in rows){
                for(int i=0;i<27;i++)if(((int)r[11]&(1<<i))!=0)feasible++;
                if(r[14]>r[18]+1e-8||r[15]<r[19]-1e-8||r[16]>r[20]+1e-8||r[17]<r[21]-1e-8)
                    throw new Exception("Middle lag lost an endpoint");
                if(r[14]<r[18]-1e-8||r[15]>r[19]+1e-8)broader++;
                if(r[12]!=r[13]){
                    if(r[12]!=3||r[13]!=5||r[9]!=5||r[15]<=10||r[19]>10)
                        throw new Exception("Unexpected jitter change");
                    changed++;
                }
                if(r[13]==3){
                    kept++;
                    if(r[16]<r[20]-1e-8||r[17]>r[21]+1e-8)widerSpeed++;
                }
            }
            Check(rows.Length==43200&&feasible==1088460&&broader==9420,
                "Ölçüm gecikmesinin ara değeri, yalnızca uç değerlerle hesaplanan geçiş aralığını genişletebiliyor");
            Check(changed==30&&kept==4770&&widerSpeed==1910,
                "Orta gecikmeyle otuz geçişte süre aşımı mümkün, kesin kalanlarda da hız aralığı değişebiliyor");
        }
        static void JitterGapChecks(){
            MiddleGapChecks();
            var rows=JitterGapRows();int[] totals=new int[6];int excluded=0,passed=0,late=0;
            foreach(var r in rows){
                int before=(int)r[12],kind=(int)r[13];totals[kind]++;
                for(int i=0;i<8;i++)if(((int)r[11]&(1<<i))==0)excluded++;
                if(before==3&&kind==2)passed++;
                if(before==3&&kind==5)late++;
                if(r[14]>r[15]||r[16]<=0||r[16]>r[17]||
                    kind==3&&(before!=3||r[14]<=0||r[15]>10))throw new Exception("Lag envelope");
            }
            Check(rows.Length==43200&&excluded==38610&&totals[0]==1200&&totals[1]==4380&&
                totals[2]==21780&&totals[3]==4800&&totals[4]==0&&totals[5]==11040,
                "Her ölçümün iki olası gecikmesi için yalnızca mesafelerle bağdaşan geçmişler kalıyor");
            Check(passed==530&&late==650,
                "Değişken gecikmede 530 örnekte geçiş gerçekleşmiş olabilir, 650 örnekte ise süre aşılabilir");
        }
        static void ReceiptGapChecks(){
            JitterGapChecks();
            var rows=ReceiptGapRows();int[] totals=new int[6];int lost=0,ambiguous=0;
            foreach(var r in rows){
                int previous=(int)r[17],kind=(int)r[18];totals[kind]++;
                if(kind==2&&previous==3)lost++;
                if(kind==5&&previous==4)ambiguous++;
                if(kind==3&&(previous!=3||r[19]<=0||r[20]>10||r[19]>r[20]||r[21]<=0||r[22]<r[21]))
                    throw new Exception("Wider age interval gained certainty");
                double a=r[24]*.001,b=r[25]*.001;
                double slow=r[8]+400,fast=r[8]-400;
                bool past=a*(r[11]-.5*slow*a)>=r[10],possible=b*(r[12]-.5*fast*b)>=r[9];
                a+=.010;b+=.010;
                bool certain=a*(r[11]-.5*slow*a)>=r[10],reachable=b*(r[12]-.5*fast*b)>=r[9];
                if(kind!=(r[9]==0?0:past?1:possible?2:certain?3:reachable?5:4))
                    throw new Exception("Distance domain disagreement");
            }
            Check(rows.Length==43200&&totals[0]==1200&&totals[1]==4820&&totals[2]==20740&&
                totals[3]==5980&&totals[4]==0&&totals[5]==10460,
                "Ortak alım gecikmesi ölçüm aralıklarını değiştirmeden yaklaşma zamanını belirsizleştiriyor");
            Check(lost==5610&&ambiguous==1010,"Ek iki ms belirsizlikte 5.610 geçişin çoktan gerçekleşmiş olma olasılığı doğuyor");
        }
        static void DeliveryGapChecks(){
            ReceiptGapChecks();
            var rows=DeliveryGapRows();int[] totals=new int[6];int changed=0,passed=0;
            foreach(var r in rows){
                int exact=(int)r[17],kind=(int)r[18];totals[kind]++;
                if(exact==3&&kind!=3){changed++;if(kind==2)passed++;}
                if(kind==3&&(exact!=3||r[19]<=0||r[20]>10||r[19]>r[20]||r[21]>r[22]))
                    throw new Exception("Aged bounds");
                // Test extremal distances without evaluating a square root.
                double a=(r[13]-.5)*.001,b=(r[13]+.5)*.001;
                double d=r[8],x=r[9],y=r[10];
                if(kind==0){if(x!=0)throw new Exception("Initial contact");continue;}
                bool allPast=a*(r[11]-.5*a*(d+400))>=y;
                bool somePast=b*(r[12]-.5*b*(d-400))>=x;
                a+=.010;b+=.010;
                bool allReach=a*(r[11]-.5*a*(d+400))>=y;
                bool someReach=b*(r[12]-.5*b*(d-400))>=x;
                if(kind!=(allPast?1:somePast?2:allReach?3:someReach?5:4))
                    throw new Exception("Age classification");
            }
            Check(rows.Length==43200&&totals[0]==1200&&totals[1]==4820&&totals[2]==13060&&
                totals[3]==11590&&totals[4]==1010&&totals[5]==11520&&changed==2250&&passed==980,
                "Ölçüm yaşının yarım ms belirsizliği 980 yaklaşımda çizginin çoktan geçilmiş olmasına izin veriyor");
            Check(AtDelivery(0,0,1,2,.5)==0&&AtDelivery(1,1,1.5,2,.5)==1&&AtDelivery(1,2.5,4,2,.5)==2&&
                AtDelivery(1,3,11.5,2,.5)==3&&AtDelivery(1,12.5,14,2,.5)==5,
                "Tam varış anı geçmişe, tam son an on ms aralığına dahil ediliyor");
        }
        static void UnevenGapChecks(){
            DeliveryGapChecks();
            var rows=UnevenGapRows();int[] totals=new int[4];int gain=0,lost=0,ties=0,beyond=0;
            foreach(var r in rows){
                int kind=(int)r[20];totals[kind]++;
                if(kind!=r[33]&&r[33]!=3)throw new Exception("Two reports contradicted");
                if(kind!=r[36]){
                    if(kind==0)gain++;else if(kind==1)beyond++;else lost++;
                }
                if(kind==0&&Math.Abs(r[22]-10)<1e-8)ties++;
                if(r[25]+r[41]!=65||r[13]<r[18]-1e-8||r[13]>r[19]+1e-8)
                    throw new Exception("Uneven distances");
                CheckGapRange(r,r[41]/1000);
            }
            Check(rows.Length==14400&&totals[0]==6650&&totals[1]==3640&&totals[2]==400&&totals[3]==3710&&
                gain==80&&beyond==40&&lost==200&&ties==100,
                "Ölçüm aralıkları değişince 120 belirsizlik çözülüyor, 200 kesin geçiş belirsizleşiyor");
            Check(Math.Abs(GapSpeed(2,8.375,19.455,0,.025,.040,1000,true)-240)<1e-8&&
                Math.Abs(GapSpeed(2,8.25,19.97,0,.025,.040,1000,false)-240)<1e-8&&
                Math.Abs(GapSpeed(2,12.56,19.7475,0,.040,.025,1000,true)-240)<1e-8&&
                Math.Abs(GapSpeed(2,12.24,19.6775,0,.040,.025,1000,false)-240)<1e-8,
                "25 ve 40 ms aralıkların iki sıralamasında da ivmenin işaret değiştirdiği hız sınırları korunuyor");
        }
        static void SharedGapChecks(){
            UnevenGapChecks();
            var rows=SharedGapRows();int[] totals=new int[4];int gain=0,narrow=0,ties=0;
            foreach(var r in rows){
                int kind=(int)r[20];totals[kind]++;
                if(kind!=r[36]){
                    if(r[36]!=3||kind!=0)throw new Exception("Changed resolved report");
                    gain++;
                }
                if(kind==0&&Math.Abs(r[22]-10)<1e-8)ties++;
                if(r[18]>r[37]+1e-8||r[19]<r[38]-1e-8)narrow++;
                if(r[18]<r[37]-1e-8||r[19]>r[38]+1e-8||r[28]<r[39]-1e-8||r[29]>r[40]+1e-8||
                    r[13]<r[18]-1e-8||r[13]>r[19]+1e-8)throw new Exception("Distance consistency");
                CheckGapRange(r,r[25]/1000);
            }
            Check(rows.Length==14400&&totals[0]==6770&&totals[1]==3600&&totals[2]==400&&totals[3]==3630&&
                gain==50&&narrow==320&&ties==110,"Tek hız geçmişi 320 aralığı daraltıyor ve 50 ek geçişi ayırıyor");
            Check(Math.Abs(SharedSpeed(2,8.375,15.1875,0,.025,1000,true)-240)<1e-9&&
                Math.Abs(SharedSpeed(2,8.25,15.3125,0,.025,1000,false)-240)<1e-9,
                "Ters yönlü iki ivme değişiminde en düşük ve en yüksek giriş hızları ayrı ayrı doğrulanıyor");
        }
        static void ThirdGapChecks(){
            SharedGapChecks();
            var rows=ThirdGapRows();int[] totals=new int[4];int gain=0,miss=0,shrunk=0,ties=0;
            foreach(var r in rows){
                int kind=(int)r[20];totals[kind]++;
                if(kind!=r[33]){
                    if(r[33]!=3||kind==2)throw new Exception("Third report contradiction");
                    if(kind==0)gain++;else miss++;
                }
                if(r[18]>r[34]+1e-8||r[19]<r[35]-1e-8)shrunk++;
                if(kind==0&&Math.Abs(r[22]-10)<1e-8)ties++;
                if(r[13]<r[18]-1e-8||r[13]>r[19]+1e-8)throw new Exception("True gap excluded");
                foreach(double x in new[]{r[18],r[13],r[19]}){
                    double lower,upper;ThirdSpeed(r,x,out lower,out upper);
                    if(lower>upper+1e-8||x==r[13]&&(r[10]<lower-1e-8||r[10]>upper+1e-8))
                        throw new Exception("Third report interval");
                    if(kind!=0&&kind!=1)continue;
                    foreach(double v in new[]{lower,upper})foreach(double gainNow in new[]{-400.0,400.0})
                    foreach(double change in new[]{.003,.010}){
                        var crossing=SwitchedEntry(x,v,r[4]-r[6],gainNow,change);
                        if(kind==0&&!(crossing[0]>=r[21]-1e-8&&crossing[0]<=r[22]+1e-8&&
                            crossing[1]>=r[23]-1e-8&&crossing[1]<=r[24]+1e-8))
                            throw new Exception("Three sample crossing");
                        if(kind==1&&crossing[0]>=0)throw new Exception("Unexpected third crossing");
                    }
                }
            }
            Check(rows.Length==14400&&totals[0]==6720&&totals[1]==3600&&totals[2]==400&&totals[3]==3680,
                "Üçüncü ölçüm daha önce belirsiz olan 330 geçiş ve 190 gecikmeyi ayırıyor");
            Check(gain==330&&miss==190&&shrunk==110&&ties==110,
                "Hız aralıklarının uyuşmadığı mesafeler eleniyor, son anda varanlar korunuyor");
        }
        static void IntervalGapChecks(){
            ThirdGapChecks();
            var rows=IntervalGapRows();var prior=ChangingGapRows();
            int[] lost=new int[3],miss=new int[3];int tied=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];int group=i/prior.Length,kind=(int)r[20];
                var before=prior[i%prior.Length];
                if(r[17]!=before[17]||r[27]!=before[27]||r[28]>=before[28]||r[29]<=before[29])
                    throw new Exception("Time interval reports");
                if(kind!=before[20]){
                    if(kind!=3||before[20]==2)throw new Exception("Time interval class");
                    if(before[20]==0)lost[group]++;else miss[group]++;
                    if(Math.Abs(before[22]-10)<1e-8)tied++;
                }
                if(kind!=0&&kind!=1)continue;
                double d=r[4]-r[6];
                foreach(double old in new[]{r[27]-r[16]/2,r[27]+r[16]/2})
                foreach(double g in new[]{r[18],r[19]})
                foreach(double ms in new[]{r[25]-r[31],r[25],r[25]+r[31]})
                foreach(double change in new[]{-400.0,400.0}){
                    double h=ms/1000,v=(old-g)/h-.5*(d+change)*h;
                    foreach(double gain in new[]{-400.0,400.0}){
                        var crossing=SwitchedEntry(g,v,d,gain,.010);
                        if(kind==0&&!(crossing[0]>=r[21]-1e-8&&crossing[0]<=r[22]+1e-8&&
                            crossing[1]>=r[23]-1e-8&&crossing[1]<=r[24]+1e-8))
                            throw new Exception("Time interval range");
                        if(kind==1&&crossing[0]>=0)throw new Exception("Time interval arrival");
                    }
                }
            }
            Check(rows.Length==43200&&lost[0]==150&&lost[1]==280&&lost[2]==700&&tied==300,
                "Ölçüm aralığındaki yarım milisaniyelik belirsizlik 150 kesin geçişi belirsiz kılıyor");
            Check(miss[0]==150&&miss[1]==200&&miss[2]==640,
                "İki milisaniyelik belirsizlikte 640 kesin gecikme artık kesin değil");
        }
        static void ChangingGapChecks(){
            IntervalGapChecks();
            var rows=ChangingGapRows();var reference=PairedGapRows();
            int[] totals=new int[4];int lost=0,miss=0,edge=0;
            for(int k=0;k<rows.Length;k++){
                var r=rows[k];var prior=reference[k];int kind=(int)r[20];totals[kind]++;
                if(kind!=prior[20]){
                    if(kind!=3)throw new Exception("Stronger classification with less history");
                    if(prior[20]==0)lost++;
                    if(prior[20]==1)miss++;
                }
                if(kind==0&&Math.Abs(r[22]-10)<1e-8)edge++;
                double h=r[25]/1000,d=r[4]-r[6];
                if(r[27]!=prior[27]||r[17]!=prior[17]||Math.Abs(r[28]-prior[28]+200*h)>1e-8||
                    Math.Abs(r[29]-prior[29]-200*h)>1e-8)throw new Exception("Different reports");
                if(kind!=0&&kind!=1)continue;
                foreach(double old in new[]{r[27]-r[16]/2,r[27]+r[16]/2})
                foreach(double g in new[]{r[18],r[19]})
                foreach(double a in new[]{-400.0,400.0})foreach(double b in new[]{-400.0,400.0}){
                    // a for the older half of the interval, b for the newer.
                    double v=(old-g)/h-h*(.5*d+(a+3*b)/8);
                    foreach(double gain in new[]{-400.0,400.0})foreach(double change in new[]{.003,.010}){
                        var crossing=SwitchedEntry(g,v,d,gain,change);
                        if(kind==0&&!(crossing[0]>=r[21]-1e-8&&crossing[0]<=r[22]+1e-8&&
                            crossing[1]>=r[23]-1e-8&&crossing[1]<=r[24]+1e-8))
                            throw new Exception("Changing gap speed");
                        if(kind==1&&crossing[0]>=0)throw new Exception("Unexpected arrival after varying speed");
                    }
                }
            }
            Check(rows.Length==14400&&totals[0]==6390&&totals[1]==3410&&totals[2]==400&&totals[3]==4200,
                "Ölçümler arasında hızın farklı değişebilmesi 200 kesin geçişi ve 20 gecikmeyi belirsiz kılıyor");
            Check(lost==200&&miss==20&&edge==100,
                "Aynı mesafe bildirimleriyle en geç varış tam onuncu milisaniyedeyse geçiş kesin kalıyor");
        }
        static void PairedGapChecks(){
            ChangingGapChecks();
            var rows=PairedGapRows();int[] totals=new int[4];int tighter=0,edge=0,ties=0;
            foreach(var r in rows){
                int kind=(int)r[20];totals[kind]++;
                if(Math.Abs(r[26]-r[27])>r[16]/2+1e-8||r[10]<r[28]-1e-8||r[10]>r[29]+1e-8)
                    throw new Exception("Paired gap interval");
                if(r[24]>r[30]+1e-8)throw new Exception("Shared gap widened speed");
                if(r[24]<r[30]-1e-8)tighter++;
                if(kind==0&&Math.Abs(r[22]-10)<1e-8)edge++;
                if(Math.Abs(r[26]-11.125)<1e-8&&r[27]==11.25&&r[16]==.25)ties++;
                if(kind!=0&&kind!=1)continue;
                double h=r[25]/1000,d=r[4]-r[6];
                foreach(double old in new[]{r[27]-r[16]/2,r[26],r[27]+r[16]/2})
                foreach(double g in new[]{r[18],r[13],r[19]}){
                    double v=(old-g)/h-.5*d*h;
                    foreach(double gain in new[]{-400.0,400.0})foreach(double change in new[]{.003,.010}){
                        var crossing=SwitchedEntry(g,v,d,gain,change);
                        if(kind==0&&!(crossing[0]>=r[21]-1e-8&&crossing[0]<=r[22]+1e-8&&
                            crossing[1]>=r[23]-1e-8&&crossing[1]<=r[24]+1e-8))
                            throw new Exception("Paired gap crossing");
                        if(kind==1&&crossing[0]>=0)throw new Exception("Unexpected paired gap arrival");
                    }
                }
            }
            Check(rows.Length==14400&&totals[0]==6590&&totals[1]==3430&&totals[2]==400&&totals[3]==3980,
                "İki aralık ölçümüyle 6590 geçiş kesin, 3430 geçiş ufkun ötesinde");
            Check(tighter==1610&&edge>=50&&ties==10,
                "Ortak mesafe 1610 hız aralığını daraltıyor, ızgara ve ufuk eşitlikleri korunuyor");
        }
        static void RoundedPairChecks(){
            PairedGapChecks();
            var rows=RoundedPairRows();int[] totals=new int[4];int lost=0,miss=0;
            foreach(var r in rows){
                int kind=(int)r[20];totals[kind]++;
                if(r[10]<r[27]||r[10]>r[28])throw new Exception("Speed interval");
                if(kind==3){
                    if(r[29]==0)lost++;
                    if(r[29]==1)miss++;
                }
                if(kind==2)continue;
                double d=r[4]-r[6];
                foreach(double v in new[]{r[27],r[10],r[28]})foreach(double g in new[]{r[18],r[13],r[19]})
                    foreach(double gain in new[]{-400.0,400.0})foreach(double change in new[]{.003,.010}){
                        var crossing=SwitchedEntry(g,v,d,gain,change);
                        if(kind==0&&!(crossing[0]>=r[21]-1e-8&&crossing[0]<=r[22]+1e-8&&
                            crossing[1]>=r[23]-1e-8&&crossing[1]<=r[24]+1e-8))
                            throw new Exception("Two rounded quantities");
                        if(kind==1&&crossing[0]>=0)throw new Exception("Unexpected crossing");
                    }
            }
            Check(rows.Length==21600&&totals[0]==10190&&totals[1]==5830&&totals[2]==600&&
                totals[3]==4980&&lost==640&&miss==770,
                "Hız da yuvarlanınca 640 kesin geçiş ve 770 kesin gecikme belirsiz kalıyor");
            bool refused=false;
            try{GapEnvelope(1,.5,32,500,64);}catch(ArgumentOutOfRangeException){refused=true;}
            Check(refused&&GapEnvelope(4,1,320,800,64)[2]==3,
                "İlk hız sıfır olabilirse hesap duruyor, tam onuncu milisaniyedeki olası geçiş dışlanmıyor");
        }
        static void RoundedGapChecks(){
            RoundedPairChecks();
            var rows=RoundedGapRows();var cases=new int[4,4];int faster=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];int state=(int)r[20];cases[i%4,state]++;
                if(r[13]<r[18]||r[13]>r[19])throw new Exception("Gap outside interval");
                double d=r[4]-r[6];
                if(state!=0){
                    if(r[21]!=-1||r[24]!=-1)throw new Exception("Uncertain entry");
                    continue;
                }
                foreach(double g in new[]{r[18],r[13],r[19]})foreach(double a in new[]{-400.0,400.0})
                    foreach(double t in new[]{.003,.010}){
                        var crossing=SwitchedEntry(g,r[10],d,a,t);
                        if(!(crossing[0]>=r[21]-1e-9&&crossing[0]<=r[22]+1e-9&&
                            crossing[1]>=r[23]-1e-9&&crossing[1]<=r[24]+1e-9))
                            throw new Exception("Rounded gap envelope");
                    }
                if(d<400&&r[24]>Math.Sqrt(r[10]*r[10]-2*(d-400)*r[18]))faster++;
            }
            Check(rows.Length==7200&&cases[0,0]==1200&&cases[1,0]==1180&&cases[2,0]==830&&
                cases[3,0]==400&&cases[3,1]==400&&cases[3,2]==200&&cases[3,3]==800,
                "Mesafe yuvarlamasında olası başlangıç teması ve belirsiz geçiş ayrı tutuluyor");
            Check(faster==910&&GapEnvelope(.5,1,240,1000)[2]==2&&GapEnvelope(2.4,.2,240,1000)[2]==3,
                "Hızlanan 910 geometride en yüksek geçiş hızı aralığın uzak kenarında");
        }
        static void SwitchedEntryChecks(){
            RoundedGapChecks();
            var rows=SwitchedEntryRows();int hits=0,opposite=0;
            foreach(var r in rows){
                double v=r[10],g=r[13],d=r[4]-r[6],gain=r[9];
                double lo=0,hi=.010;
                for(int j=0;j<52;j++){
                    double t=.5*(lo+hi),tail=Math.Max(t-.003,0);
                    if(v*t+.5*(gain-d)*t*t-gain*tail*tail<g)lo=t;else hi=t;
                }
                if(r[24]<0){
                    if(!Near(hi,.010)||r[20]>=0||r[25]>=0)throw new Exception("Unobserved crossing");
                    continue;
                }
                hits++;
                if(!Near(r[24],1000*hi)||!Near(r[25],v+(gain-d)*hi-2*gain*Math.Max(0,hi-.003))||
                    !(r[24]>=r[20]&&r[24]<=r[21]&&r[25]>=r[22]&&r[25]<=r[23])||r[18]<0)
                    throw new Exception("Speed after reversal");
                if((r[24]-r[18])*(r[25]-r[19])>0)opposite++;
            }
            Check(rows.Length==3600&&hits==2400&&opposite==1200,
                "Ölçümden 3 ms sonra yön değiştiren ek ivme 1.200 geçişi daha erken ama yavaş ya da daha geç ama hızlı yapıyor");
            var early=SwitchedEntry(.24,240,1000,400,.003);
            var border=SwitchedEntry(2.35,240,1000,0,.010);
            Check(early[0]>0&&early[0]<3&&Near(border[0],10)&&Near(border[1],230)&&
                SwitchedEntry(2.35,240,1000,400,.010)[0]<10&&SwitchedEntry(2.35,240,1000,-400,.010)[0]==-1,
                "İlk parçada ve tam sınırda geçiş sayılıyor, süresi dolan ölçüm geleceğe uzatılmıyor");
        }
        static void EntrySpeedChecks(){
            SwitchedEntryChecks();
            var rows=EntrySpeedRows();int hits=0,matched=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];var neutral=rows[i-i%3+1];
                if(r[10]<=0||r[17]<=0||r[13]<=0||r[10]!=neutral[10]||r[13]!=neutral[13]||
                    !Near(r[17]-neutral[17],r[9]*.010)||!Near(r[16]-neutral[16],-r[9]*.00005))
                    throw new Exception("Unmatched entry geometry");
                if(r[16]>0){
                    if(r[18]!=-1||r[19]!=-1)throw new Exception("Missing crossing");
                    continue;
                }
                hits++;
                double lo=0,hi=.010;
                for(int j=0;j<52;j++){
                    double t=.5*(lo+hi),speed=r[10]+(r[17]-r[10])*t/.010;
                    if(.5*t*(r[10]+speed)<r[13])lo=t;else hi=t;
                }
                if(!Near(1000*hi,r[18])||!Near(2*r[13]/hi-r[10],r[19]))
                    throw new Exception("Entry before next report");
                if(i%3==1&&rows[i-1][18]>r[18]&&r[18]>rows[i+1][18]&&
                    rows[i-1][19]<r[19]&&r[19]<rows[i+1][19])matched++;
            }
            Check(rows.Length==5400&&hits==3600,"On milisaniyedeki 3.600 geçişin anı ve bağıl hızı iki hesapta uyuşuyor");
            Check(matched==1200,"Aynı son ölçümden başlayan 1.200 üçlüde hızlanan yaklaşım daha erken ve daha hızlı geçiyor");
        }
        static void ContinuousSpeedChecks(){
            EntrySpeedChecks();
            var rows=ContinuousSpeedRows();
            var tighter=new int[10];var used=new int[10];
            foreach(var r in rows)for(int k=0;k<10;k++){
                int start=16+21*(k/5),o=start+1+4*(k%5);
                double previous=r[start];
                for(int j=0;j<4;j++){
                    if(!(r[o+j]>=previous-1e-9&&r[o+j]<=r[13]+1e-9))
                        throw new Exception("Unsafe speed interval");
                    previous=r[o+j];
                }
                if(r[o+2]>r[start]+1e-9)tighter[k]++;
                if(r[14]!=1)continue;
                if(r[o+2]>0){
                    if(r[13]<=0)throw new Exception("Late interval");
                    used[k]++;
                }else if(r[start]>0)throw new Exception("Lost last measurement");
            }
            Check(rows.Length==75600&&used.SequenceEqual(new[]{25222,25220,25220,25220,25220,25188,25188,25186,25186,25184}),
                "Hızın ölçüldüğü an sürekli bir aralıkta kalırken iki yönde de geç güncelleme kabul edilmiyor");
            Check(tighter.SequenceEqual(new[]{13020,5160,2580,1140,0,7720,5000,2740,1560,960}),
                "Zaman aralığını bölmek güvenli açıklığı daraltmıyor, kesin ölçümün ötesinde açıklık vermiyor");
        }
        static void DiscreteSpeedChecks(){
            ContinuousSpeedChecks();
            var rows=DiscreteSpeedRows();
            var allowed=new int[6];var late=new int[6];var tighter=new int[6];
            foreach(var r in rows)for(int k=0;k<6;k++){
                int o=16+5*k;
                double end=r[o],joint=r[o+1],central=r[o+2],known=r[o+3];
                if(r[o+4]<1||joint<end-1e-9||joint>known+1e-9||known>r[13]+1e-9)
                    throw new Exception("Inconsistent age envelope");
                if(joint>end+1e-9)tighter[k]++;
                if(r[14]!=1)continue;
                if(joint>0){
                    if(r[13]<=0)throw new Exception("Late discrete pair");
                    allowed[k]++;
                }else if(end>0)throw new Exception("Lost endpoint");
                if(central>0&&r[13]<=0)late[k]++;
            }
            Check(rows.Length==75600&&allowed[0]==25222&&allowed[1]==25220&&allowed[2]==25220&&late[0]==2&&
                tighter[0]==13020&&tighter[1]==5160&&tighter[2]==0,
                "Hızın üç olası ölçüm anı birlikte ele alınınca en son ölçüm korunuyor ve geç kalan iki kabul önleniyor");
            var zeros=new double[3];
            var fallback=DiscreteTravel(.005,new[]{.004,.005,.005},zeros,zeros,0,0,100,0,1);
            Check(fallback[3]==0&&fallback[0]==fallback[1]&&fallback[0]==fallback[2],
                "Önceki hız hiçbir aday zamanda mümkün değilse yalnız son hız geçerli");
        }
        static double[][] SpeedAgeSchedule(int[] delays,bool paired=false){
            var rows=new List<double[]>();
            var cases=ApproachChangeRows();
            foreach(int delay in delays)foreach(var r in cases){
                int hz=(int)r[1];
                double side=r[0],grid=r[2],speed=r[3],a=r[4],lag=r[7]*.001;
                double age=Math.Min(delay*.001,lag),sample=lag-age,time=1.0/hz+sample;
                var x=new double[hz/10+1];
                for(int i=0;i<x.Length;i++){
                    double u=(i+1-x.Length)/(double)hz;
                    double pos=(speed+2)*u-.5*(a+200)*u*u;
                    x[i]=grid>0?side*Math.Round(side*pos/grid)*grid:pos;
                }
                double low,high;
                SpeedBounds(x,hz,grid,time,out low,out high);
                double endLow=0,endHigh=0;
                if(paired)SpeedBounds(x,hz,grid,1.0/hz+lag,out endLow,out endHigh);
                var result=new double[paired?28:delay==0?24:30];
                if(delay>0&&!paired){result[24]=delay;result[25]=age*1000;}
                Array.Copy(r,result,16);
                for(int k=0;k<4;k++){
                    double width=1<<k;
                    // Only the synthetic instrument knows the actual change.
                    double reported=width*Math.Round((speed+2-(a+200)*time+r[9]*sample)/width);
                    double residual=reported-.5*(low+high),range=width+(high-low);
                    double travel=TravelCeiling(lag,residual,range,400,age);
                    if(paired){
                        double endReading=width*Math.Round((speed+2-(a+200)*(1.0/hz+lag)+r[9]*lag)/width);
                        double endTravel=TravelCeiling(lag,endReading-.5*(endLow+endHigh),width+endHigh-endLow,400);
                        double radius=.5*width+1e-10;
                        double together=PairedTravel(lag,age,400,
                            reported-radius-high,reported+radius-low,endReading-radius-endHigh,endReading+radius-endLow);
                        result[16+3*k]=r[11]-travel;
                        result[17+3*k]=r[11]-endTravel;
                        result[18+3*k]=r[11]-together;
                        continue;
                    }
                    // Negative control. Pretend that this same residual is current.
                    if(delay>0)result[26+k]=r[11]-TravelCeiling(lag,residual,range,400);
                    double floor=r[11]-travel;
                    result[16+2*k]=floor;
                    result[17+2*k]=r[14]==1&&floor>0?1:0;
                }
                rows.Add(result);
            }
            return rows.ToArray();
        }
        // A maximum of acceleration estimates is unnecessary. One upper
        // bound follows from positions at the ends and the midpoint of the
        // preceding 100 ms. For a quadratic the second difference is exact.
        static double GapSpeedBound(double[] x,int hz,double grid,double lag,double first,double last,double limit){
            int mid=x.Length/2;
            if(mid<1||x.Length!=2*mid+1||!(0<=first&&first<=last&&last<=lag))
                throw new ArgumentException("Reading interval");
            double step=mid/(double)hz;
            double accelHigh=(x[0]-2*x[mid]+x[2*mid]+4*(grid*.5+1e-10))/(step*step);
            double low,high;
            SpeedBounds(x,hz,grid,1.0/hz+last,out low,out high);
            // Lower bound on nominal speed plus maximum extra speed,
            // valid at every possible reading time within the interval.
            return low+limit*last-Math.Max(0,limit+accelHigh)*(last-first);
        }
        static double[][] UncertainSpeedRows(){
            var rows=new List<double[]>();
            foreach(var r in ApproachChangeRows()){
                int hz=(int)r[1];
                double side=r[0],grid=r[2],speed=r[3],a=r[4],lag=r[7]*.001;
                var x=new double[hz/10+1];
                for(int i=0;i<x.Length;i++){
                    double u=(i+1-x.Length)/(double)hz;
                    double pos=(speed+2)*u-.5*(a+200)*u*u;
                    x[i]=grid>0?side*Math.Round(side*pos/grid)*grid:pos;
                }
                const double limit=400;
                double first=Math.Max(0,lag-.006),last=Math.Max(0,lag-.004);
                double lower=GapSpeedBound(x,hz,grid,lag,first,last,limit);
                double centre=Math.Max(0,lag-.005),low,high;
                SpeedBounds(x,hz,grid,1.0/hz+centre,out low,out high);
                var result=new double[34];
                Array.Copy(r,result,16);
                for(int k=0;k<6;k++){
                    double width=k<3?1:4;
                    // Only the simulated instrument knows the actual age.
                    double sample=Math.Max(0,lag-(4+k%3)*.001);
                    double speedAt=speed+2-(a+200)*(1.0/hz+sample)+r[9]*sample;
                    double reading=width*Math.Round(speedAt/width);
                    // A speed deficit already present by the latest possible
                    // reading cannot be made up by accelerating at the limit.
                    double deficit=Math.Max(0,lower-reading-width*.5-1e-10);
                    double floor=r[12]+deficit*deficit/(4*limit)+deficit*(lag-last);
                    // Negative control assumes the centre time exactly,
                    // reverting to the blind bound if no motion could fit.
                    double fixedFloor=r[12];
                    if(reading-width*.5-high<=limit*centre+1e-10&&reading+width*.5-low>=-limit*centre-1e-10)
                        fixedFloor=r[11]-TravelCeiling(lag,reading-.5*(low+high),width+high-low,limit,lag-centre);
                    result[16+3*k]=reading;result[17+3*k]=floor;result[18+3*k]=fixedFloor;
                }
                rows.Add(result);
            }
            return rows.ToArray();
        }
        static void PairedSpeedChecks(){
            DiscreteSpeedChecks();
            var rows=PairedSpeedRows();
            var used=new int[4];var tighter=new int[4];var single=new int[4];
            foreach(var r in rows)for(int k=0;k<4;k++){
                double best=Math.Max(r[16+3*k],r[17+3*k]),joint=r[18+3*k];
                if(joint>r[13]+1e-9||joint<best-1e-9||best<r[12]-1e-9)
                    throw new Exception("Invalid paired distance");
                if(joint>best+1e-9)tighter[k]++;
                if(r[14]!=1)continue;
                if(best>0)single[k]++;
                if(joint>0){
                    if(r[13]<=0)throw new Exception("Late pair");
                    used[k]++;
                }else if(best>0)throw new Exception("Lost single");
            }
            Check(rows.Length==75600&&used[0]==25222&&used[1]==25210&&used[2]==25190&&used[3]==25188&&
                single[0]==25220&&tighter[0]==12540&&tighter[1]==7320&&tighter[2]==5680&&tighter[3]==1320,
                "Farklı anlarda ölçülen iki hız aynı ivme sınırıyla bağlanınca ayrı hesaplardan kalan açıklık daralmıyor");
            bool rejected=false;
            try{PairedTravel(.01,.002,400,2,3,-3,-2);}catch(ArgumentException){rejected=true;}
            Check(rejected&&Near(PairedTravel(.01,0,400,-1,1,1,2),TravelCeiling(.01,1,0,400))&&
                Near(PairedTravel(.01,.005,400,0,0,0,0),.005),
                "Ayrı ayrı mümkün ama birlikte imkânsız hızlar reddediliyor, eşzamanlı ölçümler iki kez sayılmıyor");
        }
        static void UncertainSpeedChecks(){
            PairedSpeedChecks();
            var rows=UncertainSpeedRows();
            var used=new int[6];var late=new int[6];
            foreach(var r in rows)for(int k=0;k<6;k++){
                double floor=r[17+3*k];
                if(floor>r[13]+1e-9||floor<r[12]-1e-9||r[15]==1&&floor<=0)
                    throw new Exception("Invalid uncertain reading");
                if(r[14]!=1)continue;
                if(floor>0){
                    if(r[13]<=0)throw new Exception("Crossed before delivery");
                    used[k]++;
                }
                if(r[18+3*k]>0&&r[13]<=0)late[k]++;
            }
            Check(rows.Length==75600&&used[0]==25210&&used[1]==25180&&used[2]==25170&&
                used[3]==25174&&used[4]==25172&&used[5]==25170,
                "Hız ölçümünün zamanı bir milisaniye belirsiz olsa da hareket aralığı açıklık sınırını koruyor");
            Check(late[0]==2&&late[3]==2&&late[1]+late[2]+late[4]+late[5]==0&&
                GapSpeedBound(new double[]{0,0,0},20,0,.01,0,.01,400)<=0,
                "Zaman aralığının ortasını kesin sayan hesap iki geç güncellemeyi kabul ediyor");
        }
        static void AgedSpeedChecks(){
            UncertainSpeedChecks();
            var rows=AgedSpeedRows();
            var used=new int[2,4];var stale=new int[2,4];
            foreach(var r in rows)for(int k=0;k<4;k++){
                int i=r[24]==2?0:1;
                double floor=r[16+2*k],accept=r[17+2*k];
                if(floor>r[13]+1e-9||floor<r[12]-1e-9||accept<r[15]||accept==1&&r[13]<=0||
                    r[25]==r[7]&&!Near(floor,r[12]))throw new Exception("Stale speed bound");
                used[i,k]+=(int)accept;
                if(r[14]==1&&r[26+k]>0&&r[13]<=0)stale[i,k]++;
            }
            Check(rows.Length==151200&&used[0,0]==25216&&used[0,1]==25212&&used[0,2]==25190&&used[0,3]==25186&&
                used[1,0]==25202&&used[1,1]==25180&&used[1,2]==25186&&used[1,3]==25170,
                "Hız ölçümünün yaşı son hareket aralığına katılıyor, ilk andaki okuma sonraki hareketi açıklamıyor");
            bool rejected=false;
            try{TravelCeiling(.001,0,1,400,.002);}catch(ArgumentException){rejected=true;}
            Check(rejected&&stale[1,0]==2&&stale[1,1]==2&&Near(TravelCeiling(.01,0,0,400,.01),.02),
                "Beş milisaniye önceki hızı güncel sayan karşılaştırma iki geç ölçümü kaçırıyor");
        }
        static void TotalSpeedChecks(){
            AgedSpeedChecks();
            var rows=TotalSpeedRows();
            int[] used=new int[4];
            foreach(var r in rows)for(int k=0;k<4;k++){
                double floor=r[16+2*k],accept=r[17+2*k];
                if(floor>r[13]+1e-9||floor<r[12]-1e-9||accept<r[15]||accept==1&&r[13]<=0)
                    throw new Exception("Inconsistent total speed");
                used[k]+=(int)accept;
            }
            Check(rows.Length==75600&&used[0]==25220&&used[1]==25210&&used[2]==25184&&used[3]==25188,
                "Toplam giriş hızından önceki hız belirsizliği çıkarılınca dört ölçekte de açıklık alt sınırı korunuyor");
        }
        static void SpeedBinChecks(){
            TotalSpeedChecks();
            var rows=SpeedBinRows();
            int[] used=new int[4];
            foreach(var r in rows)for(int k=0;k<4;k++){
                double lower=r[16+2*k],accept=r[17+2*k];
                if(lower>r[13]+1e-9||lower<r[12]-1e-9||accept<r[15]||accept==1&&r[13]<=0)
                    throw new Exception("Unsafe speed report");
                used[k]+=(int)accept;
            }
            Check(rows.Length==75600&&used[0]==25220&&used[1]==25210&&used[2]==25208&&used[3]==25170,
                "Ek hızın yuvarlanmış ölçümü dört çözünürlükte ele alınıyor, güvenli kalan aralık daralmıyor");
            bool rejected=false;
            try {TravelCeiling(.01,5,1,400);}catch(ArgumentException){rejected=true;}
            Check(rejected&&Near(TravelCeiling(.01,0,0,400),.01)&&Near(TravelCeiling(.01,-4,0,400),-.02),
                "Sıfır ek hız daha önce kat edilen yolu silmiyor, erişilemez hız ölçümü reddediliyor");
        }
        static void ApproachChangeChecks(){
            SpeedBinChecks();
            var rows=ApproachChangeRows();
            int bad=0,late=0,prior=0,kept=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];var neutral=rows[i-i%3+1];
                if(r[11]>r[13]+1e-9)bad++;
                if(r[14]==1){prior++;if(r[13]<=0)late++;}
                if(r[15]==1)kept++;
                if(r[10]<=0||!Near(r[10]-neutral[10],r[9]*.001*r[7])||
                    !Near(neutral[13]-r[13],(r[10]-neutral[10])*.0005*r[7])||
                    r[12]!=neutral[12]||r[15]!=neutral[15]||r[12]>r[13]+1e-9||
                    r[15]==1&&(r[13]<=0||r[14]==0))throw new Exception("Delivery approach margin");
            }
            Check(rows.Length==75600&&bad==3428&&late==8&&prior==25284&&kept==25170,
                "Dal ve yaklaşma hızı birlikte değişince 75.600 hesapta sekiz geç güncelleme hareket yönü bilinmeden eleniyor");
        }
        static void ReversalChecks(){
            ApproachChangeChecks();
            var rows=ReversalRows();
            int overstated=0,late=0,prior=0,accepted=0;
            foreach(var r in rows){
                if(r[10]>r[12]+1e-9)overstated++;
                if(r[14]==1){prior++;if(r[12]<=0)late++;}
                if(r[15]==1)accepted++;
                if(r[11]>r[12]+1e-9||r[15]==1&&r[12]<=0)
                    throw new Exception("Reversal bound "+string.Join(" ",r));
            }
            Check(rows.Length==25200&&overstated==3128&&late==4&&prior==8456&&accepted==8428,
                "Dal ivmesi işaret değiştirince 25.200 hesapta kalan mesafenin alt sınırı geç kalmış dört öneriyi eliyor");
            double h=.0125,extra=.00736;
            bool rejected=false;
            try { ReversalFloor(0,0,1,h,extra,400); }
            catch(ArgumentException){rejected=true;}
            Check(rejected&&Near(ReversalFloor(0,0,0,h,extra,400),
                400*h*(1-Math.Sqrt(2))*extra-200*extra*extra)&&
                Near(ReversalFloor(0,0,-1,h,extra,400),-200*(h+extra)*(h+extra))&&
                Near(ReversalFloor(0,0,200*h*h,h,extra,400),200*h*h+400*h*extra-200*extra*extra),
                "İki ölçümde konum farkı sıfırken hız farkı kalabiliyor, erişilemez ölçüm reddediliyor");
        }
        static void DelayedChangeChecks(){
            ReversalChecks();
            var rows=DelayedChangeRows();
            int bad=0,late=0,kept=0,added=0,dropped=0;
            foreach(var r in rows){
                if(r[10]>r[12]+1e-9)bad++;
                if(r[14]==1&&r[12]<=0)late++;
                if(r[15]==1)kept++;
                if(r[14]>r[15])dropped++;
                if(r[14]<r[15])added++;
                if(r[11]>r[12]+1e-9||r[15]==1&&r[12]<=0||r[8]==1&&r[13]!=0)
                    throw new Exception("Onset margin "+string.Join(" ",r));
            }
            Check(rows.Length==35100&&bad==2270&&late==8&&kept==5448&&added==10&&dropped==18,
                "Dal ivmesi daha geç değiştiğinde 35.100 hesapta yeni alt sınır geç kalmış öneriyi kabul etmiyor");
        }
        static void JointMarginChecks(){
            DelayedChangeChecks();
            var rows=JointMarginRows();
            int retained=0,added=0,late=0;
            double prior=0,current=0;
            foreach(var r in rows){
                if(r[9]>r[14]||r[12]<r[11]||r[12]>r[10]||r[12]==1&&r[13]==1)
                    throw new Exception("Joint margin "+string.Join(" ",r));
                if(r[10]==1&&r[13]==1)late++;
                if(r[12]==1)retained++;
                if(r[12]>r[11])added++;
                prior+=Math.Pow((r[11]==1?r[16]:r[15])-r[17],2);
                current+=Math.Pow((r[12]==1?r[16]:r[15])-r[17],2);
            }
            Check(rows.Length==7020&&retained==1860&&added==20&&late==20&&current<prior,
                "Dal konumu ve ivmesi birlikte ele alındığında 20 zamanında ölçüm daha kullanılabiliyor, geç kalan 20 ölçüm hâlâ dışarıda");
        }
        static void DeliveryMarginChecks(){
            JointMarginChecks();
            var rows=DeliveryMarginRows();
            int bad=0,accepted=0,rejected=0;
            double before=0,after=0;
            foreach(var r in rows){
                if(r[9]>r[13]||r[11]>r[10]||r[11]==1&&r[12]==1)
                    throw new Exception("Unbounded crossing "+string.Join(" ",r));
                if(r[10]==1&&r[12]==1)bad++;
                if(r[11]==1)accepted++;
                if(r[10]==1&&r[11]==0&&r[12]==0)rejected++;
                before+=Math.Pow(r[14]-r[16],2);
                after+=Math.Pow((r[11]==1?r[15]:r[14])-r[16],2);
            }
            Check(rows.Length==7020&&bad==20&&accepted>0&&rejected>0&&after<before,
                "Teslim gecikmesiyle geç kalan 20 güncelleme konum belirsizliği hesaba katıldığında kullanılmıyor");
        }
        static void FirstReportChecks(){
            DeliveryMarginChecks();
            var rows=FirstReportRows();
            int changed=0,identified=0;
            double prior=0,current=0;
            foreach(var r in rows){
                if(r[6]!=0)changed++;
                if(r[10]!=0)identified++;
                if(r[8]>r[6]||r[9]<r[6]||r[7]>=Math.Min(r[12],r[13])||
                    r[10]!=0&&Math.Sign(r[6])!=Math.Sign(r[10])||
                    r[10]==0&&(r[11]!=r[12]||r[14]!=r[15]))
                    throw new Exception("First observation "+string.Join(" ",r));
                prior+=Math.Pow(r[14]-r[16],2);
                current+=Math.Pow(r[15]-r[16],2);
            }
            Check(rows.Length==540&&changed==360&&identified==204&&current<prior,
                "Geçişten önce gelen 540 ölçümde 360 ivme değişiminin 204 tanesi yön bakımından ayırt ediliyor");
            Check(!FirstChange(new[]{0.0,2.0},3,80,.25).Valid&&
                !FirstChange(new double[0],3,80,.25).Valid&&
                FirstChange(new[]{40.0},40,80,.25).Sign==0,
                "Eksik veya çelişkili geçmişle dalın ivmesi çıkarılmıyor, belirsiz yönde tahmin korunuyor");
        }
        static void AfterReportChecks(){
            FirstReportChecks();
            var rows=AfterReportRows();
            int helped=0,hurt=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];var fixedRow=rows[i-i%3+1];
                for(int j=8;j<=13;j++)if(r[j]!=fixedRow[j])throw new Exception("Future information");
                double speed=Math.Sqrt(r[3]*r[3]-2*r[6]*(r[4]+r[7]));
                if(!Near(r[17],speed)||!Near(r[16],2*r[6]/(r[3]+speed))||
                    r[2]==0&&(!Near(r[14],r[16])||!Near(r[15],speed))||
                    r[7]==0&&(!Near(r[14],r[12])||!Near(r[15],r[13])||!Near(r[16],.001*r[5])))
                    throw new Exception("Support change "+string.Join(" ",r));
                if(i>=rows.Length/2)for(int j=8;j<=17;j++)
                    if(!Near(r[j],rows[i-rows.Length/2][j]))throw new Exception("Mirror");
                if(r[2]!=.25||r[7]==0)continue;
                double gain=Math.Abs(r[13]-r[17])-Math.Abs(r[15]-r[17]);
                if(gain>0)helped++;else if(gain<0)hurt++;
            }
            Check(rows.Length==1620,"1.620 hesapta aynı geçmiş aynı tahmini veriyor, sonraki dal ivmesi gerçek geçiş hızını değiştiriyor");
            Check(helped>0&&hurt>0,"Dalın sonraki ivmesi bilinse bile konum yuvarlaması bazı hız tahminlerini kötüleştiriyor");
        }
        static void GridEntryChecks(){
            AfterReportChecks();
            var rows=GridEntryRows();
            int extended=0,better=0,worse=0;
            double priorTime=0,nextTime=0,priorSpeed=0,nextSpeed=0;
            foreach(var r in rows){
                double dt=r[17]-r[7];
                if(Math.Abs(r[12]-r[8])>r[4]+1e-10||r[11]>1+Math.Floor((r[7]-1.5)*r[5]+1e-8)||
                    dt<=0||r[20]<=0||!Near((r[13]+r[20])*dt/2,r[12])||!Near(r[20]+r[14]*dt,r[13]))
                    throw new Exception("Readout constraint");
                if(r[11]>1+r[5]*.075){
                    if(Math.Abs(r[9])>r[10])throw new Exception("Resolution");
                    extended++;
                }else if(r[17]!=r[16]||r[20]!=r[19])throw new Exception("Short fit changed");
                if(r[4]!=.25)continue;
                double a=Math.Abs(r[16]-r[18]),b=Math.Abs(r[17]-r[18]);
                if(b<a)better++;
                if(b>a)worse++;
                priorTime+=a*a;nextTime+=b*b;
                priorSpeed+=Math.Pow(r[19]-r[21],2);nextSpeed+=Math.Pow(r[20]-r[21],2);
            }
            Check(rows.Length==1440&&extended>0&&better*worse>0&&nextTime<priorTime&&nextSpeed<priorSpeed,
                "Bulanık eğrilikte aynı kesitin önceki örnekleri toplam hatayı düşürüyor, bazı tahminler kötüleşiyor");
            Check(Near(RoomTravel.MovingGate.CurvatureError(3,40,.25),800)&&
                Near(RoomTravel.MovingGate.CurvatureError(6,80,.25),16000.0/21)&&
                RoomTravel.MovingGate.CurvatureError(12,160,0)==0,
                "Eğrilik sınırı iki ayrı konumun yuvarlama payını içeriyor");
        }
        static void ChangingEntryChecks(){
            GridEntryChecks();
            var sets=new Dictionary<double,double[]>();
            int worse=0,longer=0;
            var rows=ChangingEntryRows();
            foreach(var r in rows){
                double dt=r[12]-r[7];
                if(dt<=0||r[14]<=0||!Near((r[9]+r[14])*dt/2,r[8])||
                    !Near(r[14]+r[10]*dt,r[9]))throw new Exception("Changing speed root");
                double[] totals;
                if(!sets.TryGetValue(r[4],out totals))sets.Add(r[4],totals=new double[4]);
                totals[0]+=Math.Pow(r[11]-r[13],2);totals[1]+=Math.Pow(r[12]-r[13],2);
                totals[2]+=Math.Pow(r[9]-r[15],2);totals[3]+=Math.Pow(r[14]-r[15],2);
                if(Math.Abs(r[12]-r[13])>Math.Abs(r[11]-r[13]))worse++;
                if(dt>1/r[5])longer++;
            }
            foreach(var v in sets.Values)if(!(v[1]<v[0]&&v[3]<v[2]))throw new Exception("Grid comparison");
            Check(rows.Length==1440&&sets.Count==5&&worse>0&&longer>0,
                "Hız değişimi beş hassasiyette toplam zaman ve hız hatasını azaltıyor, her örnekte kazanmıyor");
            foreach(double a in new[]{-1200,0,1200}){
                double gap=3-.00005*a;
                if(!Near(RoomTravel.MovingGate.CrossingDelay(gap,300,a).Value,.01))
                    throw new Exception("Analytic crossing delay");
            }
            Check(!RoomTravel.MovingGate.CrossingDelay(5,100,1000).HasValue&&
                !RoomTravel.MovingGate.CrossingDelay(6,100,1000).HasValue&&
                !RoomTravel.MovingGate.CrossingDelay(5,-100,0).HasValue&&
                !RoomTravel.MovingGate.CrossingDelay(1,1,double.NaN).HasValue,
                "Sınırda duran veya geri dönen eğriye geçiş zamanı verilmiyor");
        }
        static void BeforeEntryChecks(){
            ChangingEntryChecks();
            var rows=BeforeEntryRows();
            int uncertain=0,early=0,worse=0;
            double two=0,fit=0;
            foreach(var r in rows){
                double dt=1/r[5],t=r[7],report=t+dt;
                if(r[8]<=r[9]||r[9]<=40||r[10]>40||r[13]<=t||r[14]<=t||
                    !Near((r[8]-r[9])/dt,r[11])||!Near((r[14]-t)*r[12],r[9]-40)||
                    !Near(r[14]-r[15],r[20]+r[21])||r[17]<t||r[17]>report+1e-10)
                    throw new Exception("Invalid earlier forecast");
                if(r[18]==0)uncertain++;
                else if(t>r[15]||report<r[15])throw new Exception("Unjustified timing");
                if(report<r[15])early++;
                if(Math.Abs(r[14]-r[15])>Math.Abs(r[13]-r[15]))worse++;
                two+=Math.Pow(r[13]-r[15],2);fit+=Math.Pow(r[14]-r[15],2);
            }
            Check(rows.Length==1440&&fit<two&&worse>0&&uncertain==76&&early==16,
                "1.440 yaklaşmada tahmin yalnız geçmişten yapılıyor, ilk iç ölçüm bazen gerçek geçişten erken geliyor");
            var bird=Fresh();
            var g=bird.Room.MeasureMovingGate(bird,1,400,false,0,1);
            double inside,changed;
            var a=g.BeforeEntry(40,3,.0625,out inside);
            int next=a.Tick+16;
            g.BirdPath[next]=g.Support(a.At+.025);
            g.Entry=g.Closing=double.NaN;
            var b=g.BeforeEntry(40,3,.0625,out changed);
            Check(inside>0&&changed==0&&a.Equals(b),
                "Sonraki konum ve başvuru verisi değişince önceden verilen iki zaman tahmini aynı kalıyor");
        }
        static void EntryBoundsChecks(){
            BeforeEntryChecks();
            var rows=EntryBoundsRows();
            int old=0,current=0,bracketed=0;
            foreach(var r in rows){
                if(r[9]==0)continue;
                bracketed++;
                if(!(r[10]-1/r[5]<=r[13]&&r[13]<=r[7]&&r[7]<=r[14]&&r[14]<=r[10]&&
                    r[15]-1e-8<=r[17]&&r[17]<=r[8]&&r[8]<=r[18]&&r[18]<=r[16]+1e-8))
                    throw new Exception("Entry bounds "+string.Join(" ",r));
                if(r[15]>0||r[16]<0)old++;
                if(r[17]>0||r[18]<0)current++;
            }
            Check(rows.Length==1440&&bracketed==1364&&old==756&&current==930,
                "Hız değişimine izin veren giriş aralığı 930 dal yönünü ayırt ediyor, hesaplanan aralıklar gerçek geçişi ve hızı kapsıyor");
            var gate=RoomTravel.MovingGate.Crossing(42,36,0,40,130,460);
            Check(gate.Valid&&gate.Low<=-.6&&gate.High>=-.6&&
                !RoomTravel.MovingGate.Crossing(40.2,39.8,.25,40,130,460).Valid&&
                !RoomTravel.MovingGate.Crossing(41,39,0,40,130,460).Valid&&
                !RoomTravel.MovingGate.Crossing(41,39,0,40,460,130).Valid,
                "Kesinleşmeyen geçiş ve tutarsız hız aralığı için yön uydurulmuyor");
        }
        static void DirectionChecks(){
            EntryBoundsChecks();
            var rows=DirectionRows();
            int bounded=0,ambiguous=0,wrong=0;
            foreach(var r in rows){
                if(r[11]!=0&&(r[7]<r[13]-1/r[5]||r[7]>r[13]))
                    throw new Exception("True crossing outside bracket");
                if(r[12]!=0){
                    if(r[11]==0||r[12]!=Math.Sign(r[9]))throw new Exception("Unjustified sign");
                    bounded++;
                }else if(r[11]==0)ambiguous++;
                if(r[9]*r[10]<0)wrong++;
            }
            Check(rows.Length==1440&&bounded>0&&ambiguous>0&&wrong>0&&bounded+ambiguous<rows.Length,
                "1.440 ölçümde zaman veya yön belirsizse işaret verilmiyor, bildirilen yönler ayrı hesapla uyuşuyor");
            var points=new List<Point>();
            for(int j=0;j<=3;j++)points.Add(new Point(new[]{1,1,.75,.5}[j],0));
            int certified=RoomTravel.MovingGate.Direction(points,40,.25);
            points.RemoveAt(0);
            int missing=RoomTravel.MovingGate.Direction(points,40,.25);
            points.Clear();
            for(int i=-3;i<=0;i++)points.Add(new Point(800-(i+.5)*(i+.5),0));
            Check(certified==-1&&missing==0&&RoomTravel.MovingGate.Direction(points,40,0)==0,
                "Eksik geçmiş ve ölçümler arasında yön değiştiren tam hassasiyetli dal belirsiz kalıyor");
        }
        static void TurningGateChecks(){
            DirectionChecks();
            var rows=TurningGateRows();
            int reversed=0;
            foreach(var r in rows){
                double a=200*r[2],enter=r[5],late=r[6],v=r[15],last=r[16];
                if(enter<=1.525||enter>=1.7||Math.Abs(r[7]-r[8]-v)>1e-6||
                    Math.Abs(v-a*(1.6-enter))>1e-8||Math.Abs(last-v-a*.0125)>1e-8||
                    Math.Sign(enter-late)!=Math.Sign(a*(1.6125-enter)))
                    throw new Exception("Wrong velocity phase");
                if(r[9]==0&&Math.Abs(r[17]-v+a*(r[12]-enter))>1e-7)
                    throw new Exception("Support fit at observed crossing");
                if(r[0]==475&&r[1]==0){
                    double time=r[2]>0?1.605012563:1.597176550;
                    double closing=r[2]>0?248.865924:253.119643;
                    if(Math.Abs(time-enter)>1e-7||Math.Abs(closing-r[8])>.001)
                        throw new Exception("Reversal reference "+enter+" "+r[8]);
                }
                if(v*last<0)reversed++;
            }
            for(int i=0;i<rows.Length;i++)if(rows[i][3]<0)
                for(int j=4;j<rows[i].Length;j++)
                    if(Math.Abs(rows[i][j]-rows[i-24][j])>1e-6)throw new Exception("Reversed reflection");
            Check(rows.Length==576&&reversed>0&&reversed<rows.Length,
                "Dal yön değiştirirken son 25 ms ortalaması giriş anındaki hıza ters işaretli olabiliyor");
        }
        static void MovingGateChecks(){
            TurningGateChecks();
            var rows=MovingGateRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                if(r[5]<=1.525||r[5]>=1.7||r[8]<=0||Math.Abs(r[7]-r[8]-r[2])>1e-6||
                    Math.Sign(r[5]-r[4])!=Math.Sign(r[2])||Math.Sign(r[5]-r[6])!=Math.Sign(r[2]))
                    throw new Exception("Moving frame or stale measurement");
                if(r[3]<0)for(int j=4;j<r.Length;j++)
                    if(Math.Abs(rows[i-24][j]-r[j])>1e-6)throw new Exception("Reflection");
                if(r[0]==475&&r[1]==0){
                    double time=r[2]==0?1.601085523:r[2]>0?1.603548020:1.598750414;
                    double closing=r[2]==0?250.140810:r[2]>0?242.520588:257.701946;
                    if(Math.Abs(time-r[5])>1e-7||Math.Abs(closing-r[8])>.001)
                        throw new Exception("Independent relative crossing "+r[2]+" "+r[5]+" "+r[8]);
                }
            }
            Check(rows.Length==864,"Hareketli dalda 864 ölçümde kuşun hızıyla aradaki mesafenin kapanma hızı ayrılıyor");
        }
        static void GateSpanChecks(){
            MovingGateChecks();
            int verified=0;
            foreach(int hz in new[]{40,80,120,160})foreach(int span in new[]{50,75})
            foreach(double phase in new[]{0,.25,.5,.75,1}){
                var points=new List<Point>();
                int m=hz*span/1000;
                for(int i=0;i<=m;i++){
                    double t=(i-m)/(double)hz;
                    points.Add(new Point(12000+3*t+87*t*t,-8500-9*t+110*t*t));
                }
                double at=(phase-1)/hz;
                var fit=RoomTravel.GateVelocity(points,hz,span,phase);
                if(!fit.HasValue||(fit.Value-new Vector(3+174*at,-9+220*at)).Length>1e-7)
                    throw new Exception("Analytic velocity");
                points.RemoveAt(0);
                if(RoomTravel.GateVelocity(points,hz,span,phase).HasValue)throw new Exception("Short fit");
                verified++;
            }
            Check(verified==40,"Dört ölçüm hızında bilinen iki eksenli hız geri kazanılıyor, eksik geçmişe hız atanmıyor");
            int[] n=new int[8];
            double[,] squares=new double[8,4];
            var rows=GateSpanRows();
            int worse=0;
            foreach(var r in rows){
                int group=(r[20]==0?0:4)+(int)r[5]/40-1;
                n[group]++;
                double truth=r[10]-r[9];
                double[] estimates={r[15]-r[14],r[19]-r[18],r[22]-r[21],r[24]-r[23]};
                if(r[20]!=0&&Math.Abs(estimates[3]-truth)>Math.Abs(estimates[0]-truth))worse++;
                for(int i=0;i<4;i++)squares[group,i]+=Math.Pow(estimates[i]-truth,2);
            }
            for(int group=0;group<8;group++){
                if(n[group]!=288)throw new Exception("Rate group");
                double a=squares[group,0],b=squares[group,1],c=squares[group,2],d=squares[group,3];
                if(group<4?!(b<d&&b<c):!(d<a&&d<b&&d<c&&d<25*n[group]))
                    throw new Exception("Unexpected precision effect");
            }
            Check(rows.Length==2304&&worse>0&&worse<1152,
                "2.304 karşılaştırmada 75 ms çeyrek pikselde ortalama hatayı düşürüyor, her tekil durumda değil");
        }
        static void GateSamplingChecks(){
            GateSpanChecks();
            var rows=GateSamplingRows();
            int examples=0;
            double[,] rms=new double[6,4];
            var count=new int[6];
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];var fixedClock=rows[i-i%24];
                for(int j=7;j<12;j++)if(r[j]!=fixedClock[j])throw new Exception("Observer changed path");
                int bin=(r[20]==0?0:3)+(r[5]==40?0:r[5]==80?1:2);
                count[bin]++;
                double dt=r[8]-r[7],dv=r[10]-r[9];
                for(int k=0;k<2;k++){
                    int p=12+4*k;
                    double timeError=1000*(r[p+1]-r[p]-dt);
                    double speedError=r[p+3]-r[p+2]-dv;
                    rms[bin,2*k]+=timeError*timeError;
                    rms[bin,2*k+1]+=speedError*speedError;
                }
                if(r[0]==475&&r[2]==0&&r[3]==1&&r[4]==1.5&&r[5]==40&&r[20]==0){
                    if(Math.Abs(1000*dt+4.036645)>1e-5||Math.Abs(r[11]-r[9]-2.587287)>1e-5||
                        Math.Abs(r[10]-r[11]-3.206762)>1e-5)
                        throw new Exception("Timing contribution");
                    if(r[6]==0||r[6]==.5){
                        if(Math.Abs(r[15]-r[14]-(r[6]==0?22.405480:2.590969))>1e-5)
                            throw new Exception("Frame phase");
                        examples++;
                    }
                }
            }
            Check(rows.Length==1728&&examples==4,
                "Ölçüm saati değişse de dal aynı anda kayıyor, aynı andaki hız farkı ile erken girişin etkisi ayrılıyor");
            for(int i=0;i<6;i++){
                if(count[i]!=288)throw new Exception("Missing sampling pairs");
                for(int j=0;j<4;j++){
                    rms[i,j]=Math.Sqrt(rms[i,j]/count[i]);
                    if(!SensoryTrace.Finite(rms[i,j]))throw new Exception("Invalid sample");
                }
            }
            for(int i=0;i<3;i++){
                if(!(rms[i,2]<rms[i,0]&&rms[i,3]<rms[i,1]&&rms[i+3,2]>rms[i+3,0]))
                    throw new Exception("Projection precision");
            }
            Check(rms[0,3]<.064&&rms[2,3]<.0062&&rms[5,3]>31&&rms[5,1]<25,
                "Kesintisiz izdüşümde üç nokta girişi daha iyi ölçüyor, çeyrek pikselde sık örnekleme hız hatasını artırabiliyor");
        }
        static void RevisedTimingChecks(){
            RelativeApproachChecks();
            GateSamplingChecks();
            var rows=RevisedTimingRows();
            int retained=0,outside=0,crossed=0,discarded=0,passive=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];var fixedGoal=rows[i-i%5];
                if(r[17]>0){
                    if(r[8]!=0||r[9]!=1||r[12]!=0||Math.Abs(r[17]-r[7])>1e-10)
                        throw new Exception("Unexpected shifted approach");
                    passive++;
                }
                if(r[5]!=fixedGoal[5]||!(r[6]>0&&r[16]>0&&Math.Abs(r[15]-r[7])<.001))
                    throw new Exception("Inconsistent approach samples");
                if(r[4]==0){
                    if(r[8]!=1||r[9]!=1||r[11]!=1||r[12]!=1)throw new Exception("Fixed support");
                }else if(Math.Abs(r[4])<=1.5){
                    if(r[9]!=1||r[11]!=1||r[12]!=0||Math.Abs(r[10]-r[7])>1e-10||
                        (r[8]!=0&&r[8]!=1))throw new Exception("Revised approach");
                    retained++;
                    if(r[8]==0)discarded++;
                    if(r[0]==475&&r[2]==0&&r[3]==1&&r[4]==1.5){
                        if(r[13]!=64||fixedGoal[13]!=65||r[6]-fixedGoal[6]<20||
                            Math.Abs(r[16]-fixedGoal[16])>6)throw new Exception("Frame crossing");
                        crossed++;
                    }
                }else{
                    if(r[8]!=0||r[9]!=0||r[11]!=0||r[12]!=0)throw new Exception("Outside timing tolerance");
                    outside++;
                }
            }
            Console.WriteLine("    Yenilemede bırakılan yaklaşma ölçümü {0} / {1}",discarded,retained);
            Check(rows.Length==120&&retained==72&&outside==24,
                "Dal düzeltmesinde bağımsız iz yaklaşma süresini ayak hizasından ayırıyor, sınır aşılınca ikisini de bırakıyor");
            Check(crossed==2,"İki yönde de giriş örnek aralığı değişince kiriş hızı farkı yerel hız farkını abartıyor");
            Check(passive==72&&discarded==72,
                "Dal kayınca 72 yaklaşma süresi yalnız gözlemde korunuyor, hedef ve zamanlama belleği değişmiyor");
            int rejected=0;
            foreach(RoomTravel.ShiftCase mode in Enum.GetValues(typeof(RoomTravel.ShiftCase))){
                var bird=Fresh();
                double? sample=bird.Room.ShiftedObservation(mode);
                if(bird.Room.LastRelativeApproach.HasValue)throw new Exception("Coarse or interrupted relative trace");
                if(mode!=RoomTravel.ShiftCase.Observed){
                    if(sample.HasValue)throw new Exception("Unexpected shifted sample "+mode);
                    rejected++;continue;
                }
                if(sample!=.5)throw new Exception("Missing shifted sample");
                var stamp=new DateTime(2026,1,1);
                Func<bool,string> read=fresh=>CareReading.Read(bird,stamp,new CareSignals(),fresh,false,stamp,0,false,false,stamp,0).FootDetail;
                string detail=read(true);
                if(!detail.Contains("Son uçuşta iniş noktası değişti")||detail!=read(true)||
                    read(false).Contains("Son uçuşta iniş noktası değişti"))
                    throw new Exception("Shifted panel");
                bird.Room.Reset();
                if(bird.Room.LastShiftedNear.HasValue)throw new Exception("Shifted reset");
            }
            Check(rejected==16,"Aynı andaki tekrar tek ölçüm, çelişkili veya kopmuş yaklaşma ve geç dal kayması panelde yer almıyor");
        }
        static void ReturnedRailChecks(){
            RevisedTimingChecks();
            SlopedGripChecks();
            OccupiedGripChecks();
            DepthContinuationChecks();
            var rows=ReturnedRailRows();
            for(int i=0;i<rows.Length;i++){
                var reference=rows[i-i%3];
                for(int j=5;j<reference.Length;j++)
                    if(!(Math.Abs(rows[i][j]-reference[j])<1e-7))
                        throw new Exception("Return drift "+i+" field "+j);
            }
            foreach(int side in new[]{1,-1}){
                var b=Fresh();
                b.Room.ReturnedRail(b,side,400,3,1,false);
            }
            Check(rows.Length==108&&Near(rows[0][7],725)&&Near(rows[6][7],725.457611473996),
                "Aynı andaki geçici dal bilgisi yedi güncellemede birikmiyor, gerçek kayma korunuyor");
        }
    }
}
