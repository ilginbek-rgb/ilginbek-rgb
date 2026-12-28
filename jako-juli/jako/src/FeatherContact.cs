using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Two receptors on the folded shoulder tract. All positions are in torso
    // coordinates, so moving a perch or turning the whole bird produces no slip.
    // No action, attention target, vocal state or choice is an input here.
    internal sealed class FeatherContact
    {
        const double CentreY=.632,CentreZ=-.068,RadiusY=.14,RadiusZ=.18,MinSurfaceX=.25;
        const double DeepLimit=-.045,FullDeep=-.020,FullOuter=-.006,OuterLimit=.022;
        // A grazing point can round just inside the boundary when the skin
        // depth is subtracted again. Even a tiny positive load starts a bout.
        const double SurfaceRoundoff=32*2.220446049250313e-16;
        static readonly double[] depthKnots={DeepLimit,FullDeep,FullOuter,OuterLimit};
        internal struct Reading
        {
            public double Load,Travel;
        }
        internal struct Sample
        {
            public int Wing;
            public Point3D Tip;
            public double Pressure;
            public bool Folded;
        }
        internal static Sample At(Point3D tip,double spread)
        {
            int side=tip.X<0?-1:1;
            var sample=new Sample{Wing=side<0?0:1,Tip=tip,Folded=spread<=0};
            // Only the folded coverts have a surface in this chart. Reject
            // deep intersections, out-of-tract points and the open wing.
            if(spread>0||Math.Abs(tip.X)<MinSurfaceX)return sample;
            double patch=TractWeight(tip);
            if(patch<=0)return sample;
            double gap=Math.Abs(tip.X)-GreyMesh.Data.Profile.At(side,tip.Y,tip.Z);
            sample.Pressure=patch*DepthPressure(gap);
            return sample;
        }
        static double TractWeight(Point3D tip){
            double y=(tip.Y-CentreY)/RadiusY,z=(tip.Z-CentreZ)/RadiusZ;
            double inside=1-y*y-z*z;
            return inside<=SurfaceRoundoff?0:Life.Unit(inside*2);
        }
        static double DepthPressure(double gap){
            if(gap<=DeepLimit+SurfaceRoundoff||gap>=OuterLimit-SurfaceRoundoff)return 0;
            return Life.Unit((OuterLimit-gap)/(OuterLimit-FullOuter))*Life.Unit((gap-DeepLimit)/(FullDeep-DeepLimit));
        }
        static double CompressionLoad(Sample a,Sample b,double dt){
            int side=a.Wing==0?-1:1;
            double surface=GreyMesh.Data.Profile.At(side,a.Tip.Y,a.Tip.Z);
            double x=side*a.Tip.X,next=side*b.Tip.X;
            double lower=Math.Max(MinSurfaceX,Math.Min(x,next))-surface,upper=Math.Max(x,next)-surface;
            double area=0;
            for(int i=1;i<depthKnots.Length;i++){
                double from=Math.Max(lower,depthKnots[i-1]),to=Math.Min(upper,depthKnots[i]);
                // Pressure is linear between consecutive knots. Its midpoint
                // equals its mean over the portion actually traversed.
                if(to>from)area+=(to-from)*DepthPressure(.5*(from+to));
            }
            return dt*TractWeight(a.Tip)*area/Math.Abs(next-x);
        }

        static bool InsideDisk(double y,double z,double vy,double vz,double u){
            double cy=y+u*vy,cz=z+u*vz;
            return cy*cy+cz*cz<1;
        }
        static bool OutsideTract(Point3D a,Point3D b){
            if(Math.Max(Math.Abs(a.X),Math.Abs(b.X))<MinSurfaceX)return true;
            // Both ends can miss the shoulder disk while their chord enters it.
            double y=(a.Y-CentreY)/RadiusY,z=(a.Z-CentreZ)/RadiusZ;
            double vy=(b.Y-a.Y)/RadiusY,vz=(b.Z-a.Z)/RadiusZ,norm=vy*vy+vz*vz;
            double u=norm>0?Life.Unit(-(y*vy+z*vz)/norm):0;
            if(!InsideDisk(y,z,vy,vz,u))return true;
            double dx=b.X-a.X;
            if(Math.Abs(a.X+u*dx)>=MinSurfaceX)return false;
            // The nearest point in the disk lies between the shoulders. On
            // each accessible side the nearest point is then its inner edge.
            if(Math.Abs(a.X)>=MinSurfaceX&&InsideDisk(y,z,vy,vz,(Math.Sign(a.X)*MinSurfaceX-a.X)/dx))return false;
            if(Math.Abs(b.X)>=MinSurfaceX&&InsideDisk(y,z,vy,vz,(Math.Sign(b.X)*MinSurfaceX-a.X)/dx))return false;
            return true;
        }
        static bool ClipToTract(ref Sample a,ref Sample b,ref double dt){
            var start=a.Tip;var path=b.Tip-start;
            double y=(start.Y-CentreY)/RadiusY,z=(start.Z-CentreZ)/RadiusZ;
            double vy=path.Y/RadiusY,vz=path.Z/RadiusZ,norm=vy*vy+vz*vz;
            double middle=-(y*vy+z*vz)/norm;
            double cy=y+middle*vy,cz=z+middle*vz,inside=1-cy*cy-cz*cz;
            if(inside<=0)return false;
            double half=Math.Sqrt(inside/norm);
            double from=Math.Max(0,middle-half),to=Math.Min(1,middle+half);
            int side=a.Wing==0?-1:1;
            double x=side*start.X,dx=side*path.X;
            if(dx>0)from=Math.Max(from,(MinSurfaceX-x)/dx);
            else if(dx<0)to=Math.Min(to,(MinSurfaceX-x)/dx);
            else if(x<MinSurfaceX)return false;
            if(from>=to)return false;
            if(from>0)a=At(start+path*from,0);
            if(to<1)b=At(start+path*to,0);
            dt*=to-from;
            return true;
        }
        // A straight path on one bilinear skin cell has quadratic depth.
        // Break it wherever compression or the tract rim changes slope.
        // Four depth knots and one rim can each be crossed twice.
        static readonly int CutCount=2+2*(depthKnots.Length+1);
        readonly double[] cuts=new double[CutCount];
        static void InsertCut(double[] values,ref int count,double t){
            if(!(t>0&&t<1))return;
            int i=count;
            while(i>0&&values[i-1]>t){values[i]=values[i-1];i--;}
            values[i]=t;count++;
        }
        static void Crossings(double[] values,ref int count,double a,double b,double c){
            if(a==0){
                if(b!=0)InsertCut(values,ref count,-c/b);
                return;
            }
            double discriminant=b*b-4*a*c;
            if(discriminant<=0)return;
            // Recover the smaller root without subtracting nearly equal values.
            double root=Math.Sqrt(discriminant);
            double q=-.5*(b+(b<0?-root:root));
            InsertCut(values,ref count,q/a);
            InsertCut(values,ref count,c/q);
        }
        static void Cell(ref Reading reading,double[] values,int side,Point3D start,Point3D end,
            double skinStart,double skinEnd,double seconds,bool tapered){
            var delta=end-start;
            double bend=0;
            if(delta.Y!=0&&delta.Z!=0){
                var middle=start+.5*delta;
                double centre=GreyMesh.Data.Profile.At(side,middle.Y,middle.Z);
                bend=2*(skinStart+skinEnd-2*centre);
            }
            double slope=skinEnd-skinStart-bend;
            double gap=side*start.X-skinStart,change=side*delta.X-slope;
            int count=1;values[0]=0;
            foreach(double depth in depthKnots)Crossings(values,ref count,-bend,change,gap-depth);
            if(tapered){
                double y=(start.Y-CentreY)/RadiusY,z=(start.Z-CentreZ)/RadiusZ;
                double dy=delta.Y/RadiusY,dz=delta.Z/RadiusZ;
                Crossings(values,ref count,dy*dy+dz*dz,2*(y*dy+z*dz),y*y+z*z-.5);
            }
            values[count++]=1;
            double flat=delta.Y*delta.Y+delta.Z*delta.Z;
            // Pressure is at most quartic on each interval. Three Gauss
            // points integrate it exactly and sample the local arc speed
            // of the feather surface, independent of inward beak motion.
            for(int i=1;i<count;i++){
                double width=values[i]-values[i-1];
                if(width<=0)continue;
                double mid=values[i-1]+.5*width,offset=.5*width*Math.Sqrt(.6);
                for(int j=-1;j<=1;j++){
                    double t=mid+j*offset;
                    double pressure=DepthPressure(gap+t*(change-bend*t));
                    if(pressure<=0)continue;
                    if(tapered)pressure*=TractWeight(start+t*delta);
                    double weight=pressure*width*(j==0?8:5)/18;
                    double dx=slope+2*bend*t;
                    reading.Load+=weight*seconds;
                    reading.Travel+=weight*Math.Sqrt(flat+dx*dx);
                }
            }
        }
        static Reading Segment(Sample a,Sample b,double dt,double[] values)
        {
            // The live integrator accepts only contiguous steps. The offline
            // reference path uses its own fixed 1/60 s step.
            if(a.Wing!=b.Wing||dt<=0||!a.Folded||!b.Folded)return new Reading();
            var path=b.Tip-a.Tip;
            if(path.LengthSquared==0)return new Reading{Load=.5*(a.Pressure+b.Pressure)*dt};
            if(path.Y==0&&path.Z==0)return new Reading{Load=CompressionLoad(a,b,dt)};
            double tractA=TractWeight(a.Tip),tractB=TractWeight(b.Tip);
            if(tractA==0||tractB==0||Math.Min(Math.Abs(a.Tip.X),Math.Abs(b.Tip.X))<MinSurfaceX){
                if(!ClipToTract(ref a,ref b,ref dt))return new Reading();
                path=b.Tip-a.Tip;
            }
            // An interior ridge can be touched between two unloaded endpoints.
            // Split at grid lines even where the tract itself has full weight.
            bool tapered=tractA<1||tractB<1;
            int side=a.Wing==0?-1:1;
            var profile=GreyMesh.Data.Profile;
            var reading=new Reading();var start=a.Tip;
            double surface=profile.At(side,start.Y,start.Z),from=0;
            while(from<1){
                double to=Math.Min(1,SideProfile.NextCell(a.Tip,path,from));
                if(!(to>from))to=1;
                var point=to==1?b.Tip:a.Tip+path*to;
                double next=profile.At(side,point.Y,point.Z);
                Cell(ref reading,values,side,start,point,surface,next,dt*(to-from),tapered);
                start=point;surface=next;from=to;
            }
            return reading;
        }

        readonly Reading[] integral=new Reading[2];
        Sample last;
        double stamp=Double.NegativeInfinity;
        double coverage;
        bool interrupted,broken;
        internal bool Tracking {get;private set;}
        // A live scene can be missing a pose. Do not start the offline
        // estimate or consume the timestamp of a later valid measurement.
        internal void BeginTracking(){Tracking=true;}
        static bool Finite(double value){return !Double.IsNaN(value)&&!Double.IsInfinity(value);}
        internal void Observe(double now,Sample point)
        {
            // A broken live sample is not an invitation to use the offline path.
            BeginTracking();
            if(Finite(now)&&now==stamp)return;
            if(!Finite(now)||now<0||now<stamp||point.Wing<0||point.Wing>=integral.Length||
                !(point.Pressure>=0&&point.Pressure<=1)||
                !Finite(point.Tip.X)||!Finite(point.Tip.Y)||!Finite(point.Tip.Z)){
                interrupted=broken=true;return;
            }
            if(!broken&&!Double.IsNegativeInfinity(stamp)){
                double dt=now-stamp;
                // An unavailable folded-wing surface cannot confirm that a
                // contact ended. A side switch is clear only if its whole
                // chord stayed away from the tracts.
                if(dt<=.125+VisualClock.RoundingAllowance(now)&&last.Folded&&point.Folded&&
                    (last.Wing==point.Wing||OutsideTract(last.Tip,point.Tip))){
                    coverage+=dt;
                    var delta=Segment(last,point,dt,cuts);
                    integral[point.Wing].Load+=delta.Load;
                    integral[point.Wing].Travel+=delta.Travel;
                }else interrupted=true;
            }
            broken=false;
            last=point;stamp=now;
        }
        internal bool CompleteInterval(){
            bool complete=!interrupted&&coverage>=.85-VisualClock.RoundingAllowance(stamp);
            // Keep the last accepted stamp as a watermark during a rollback.
            // If the whole clock restarted, rebase in the next interval.
            if(broken)stamp=Double.NegativeInfinity;
            coverage=0;interrupted=broken=false;
            return complete;
        }
        internal Reading Take(int wing)
        {
            var reading=integral[wing];integral[wing]=new Reading();
            return reading;
        }
        internal void Clear()
        {
            stamp=Double.NegativeInfinity;
            coverage=0;Tracking=interrupted=broken=false;
            integral[0]=integral[1]=new Reading();
        }

        // Without a rendered pose, integrate the existing motor trajectory
        // against the same surface. Cache the trace for long offline advances.
        static class Offline
        {
            internal static readonly Reading[] Path=Build();
            static Reading[] Build()
            {
                const int hz=60;
                var path=new Reading[FeatherSense.CareSeconds];
                var values=new double[CutCount];
                var m=new BirdMotion();
                for(int wing=0;wing<2;wing++){
                    var previous=new Sample();
                    for(int i=0;i<=path.Length*hz;i++){
                        double stroke=FeatherSense.Stroke(i/(double)hz);
                        m.HeadTurn=(wing==0?-1:1)*FeatherSense.BrushTurn(stroke);
                        m.HeadTilt=FeatherSense.BrushTilt(stroke);
                        var current=At(FeedingPose.LocalTip(m),0);
                        if(i>0){
                            var d=Segment(previous,current,1.0/hz,values);
                            // Without live posture use a symmetric estimate. Tiny
                            // asymmetries of the reference mesh must not teach a side.
                            path[(i-1)/hz].Load+=.5*d.Load;
                            path[(i-1)/hz].Travel+=.5*d.Travel;
                        }
                        previous=current;
                    }
                }
                return path;
            }
        }
        internal static Reading Estimate(int elapsed)
        {
            return elapsed>=0&&elapsed<Offline.Path.Length?Offline.Path[elapsed]:new Reading();
        }
    }

    // Local sensory prediction only. One adjustment after a complete bout,
    // including the first quiet interval in which the afferent settles.
    public sealed class FeatherPrediction
    {
        public double HoldWeight,SlideWeight,LastError;
        public long Bouts;
        public FeatherResponse Response;
        FeatherForecast forecast;
        internal double? ExpectedChange {get{return active?(double?)forecast.Value:null;}}
        // A partial encounter cannot be resumed through a gap in observation.
        bool active,needQuiet=true;
        double initial,expected,pressure,slip,lastLoaded;
        const double TwoRelativeUnits=4.440892098500626e-16;

        internal void Observe(bool measured,FeatherContact.Reading input,double priorStrain,
            double priorSignal,double signal,double rate)
        {
            if(!measured||!(rate>0&&rate<=1)||1-rate==1||
                !(input.Load>=0&&input.Load<double.PositiveInfinity)||
                !(input.Travel>=0&&input.Travel<double.PositiveInfinity)||
                input.Load==0&&input.Travel>0||
                !(priorSignal>=0&&priorSignal<=1)||!(signal>=0&&signal<=1)||
                !(priorStrain>=0&&priorStrain<=1)){
                if(Response!=null)Response.Interrupt();
                active=false;needQuiet=true;return;
            }
            if(needQuiet){needQuiet=input.Load>0;return;}
            if(!active){
                if(input.Load<=0)return;
                if(priorStrain<.015){
                    // A change in sensitivity mid-contact cannot supply
                    // the missing onset of an independent encounter.
                    if(Response!=null)Response.Interrupt();
                    needQuiet=true;return;
                }
                active=true;initial=priorStrain;expected=priorSignal;pressure=slip=0;
            }
            expected+=rate*(initial-expected);
            pressure+=input.Load;slip+=input.Travel;
            // Recover the receptor input from its own filtered observations.
            // A late change has had less time to reach the afferent than an
            // early one. Only the last loaded and first quiet step count.
            double sensed=Life.Unit(priorSignal+(signal-priorSignal)/rate);
            double hold=1-Math.Exp(-pressure),slide=1-Math.Exp(-slip/.05);
            if(input.Load>0){
                double broad=hold*HoldWeight+slide*SlideWeight;
                forecast=new FeatherForecast{Broad=broad,Value=Math.Max(-1,Math.Min(1,broad))};
                if(Response!=null)Response.Forecast(hold,slip,ref forecast);
                lastLoaded=sensed;return;
            }
            active=false;
            double observed=Math.Max(-1,Math.Min(1,(initial-.5*(sensed+lastLoaded))/initial));
            // Inversion also amplifies jitter. Compare endpoint disagreement
            // with the innovation after allowing for residual settling.
            // Scale the whole update so uncertainty cannot teach a zero result.
            double innovation=expected-signal,scatter=.5*(sensed-lastLoaded);
            double evidence=innovation*innovation,variance=scatter*scatter;
            double weight=1,target=observed;
            if(Math.Abs(scatter)>TwoRelativeUnits/rate){
                double confidence=evidence/(evidence+variance);
                // A weak, slowly filtered signal may still carry evidence when
                // its inverse is noisy. Compare both steps in afferent units.
                double disagreement=rate*(sensed-lastLoaded);
                double support=evidence/(evidence+disagreement*disagreement);
                double filtered=Math.Max(-1,Math.Min(1,innovation/initial));
                double residual=(1-confidence)*support*support;
                weight=confidence+residual;
                target=confidence*observed+residual*filtered;
            }
            LastError=target-weight*forecast.Value;
            if(weight>1e-8){
                if(Response==null)Response=new FeatherResponse();
                Response.Learn(hold,slip,forecast,target/weight,weight);
            }else if(Response!=null)Response.Interrupt();
            // The original synapses continue to learn against their own
            // prediction. Their error is an independent reference next time.
            double step=.18*(target-weight*forecast.Broad)/(.20+hold*hold+slide*slide);
            HoldWeight=Math.Max(-1,Math.Min(1,HoldWeight+step*hold));
            SlideWeight=Math.Max(-1,Math.Min(1,SlideWeight+step*slide));
            if(Bouts<long.MaxValue)Bouts++;
        }
        internal bool Valid(){
            return Math.Abs(HoldWeight)<=1&&Math.Abs(SlideWeight)<=1&&Math.Abs(LastError)<=3&&Bouts>=0&&
                (Response==null||Response.Valid(Bouts));
        }
    }
}
