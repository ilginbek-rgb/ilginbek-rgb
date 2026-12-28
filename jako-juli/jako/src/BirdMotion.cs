using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    sealed class FootPose
    {
        internal const double TipPad=.010,DigitRadius=.024,MiddleRadius=.020,EndRadius=.017,LegLink=.13;
        internal const double FirstJoint=.28,SecondJoint=.57,LastJoint=.79;
        const double DigitBase=.035,FreeBend=.13;
        internal const double DigitSpan=DigitBase*1.9;
        internal static readonly Point3D HipCentre=new Point3D(0,.125,.01);
        internal static Point3D Hip(int index){return HipCentre+new Vector3D(index==0?-.153:.153,0,0);}
        internal bool RightSide;
        internal double InwardRoom=double.PositiveInfinity,Repositioning;
        internal double InwardScale {get{return Life.Unit(InwardRoom/DigitSpan);}}
        public double X,Lift,Grip,Air,Tuck,Load;
        internal double DepthShift,Suspension;
        internal double RemoteRadius,RemoteX,RemoteSlope,RemoteWeight,RemoteUp;
        // The two lines can agree at the grip and still separate under a
        // toe. The maximum absolute error of two lines over the digit fan
        // is the palm error plus half the width times the slope error.
        internal bool OnMeasuredBranch(double origin,double heightError,double screenSlope){
            if(!(RemoteUp>=.1&&RemoteUp<=1&&Math.Abs(RemoteX-origin)<TipPad))return false;
            double change=screenSlope/RemoteUp+RemoteSlope;
            double error=heightError/RemoteUp+(origin-RemoteX)*RemoteSlope+(X-origin)*change;
            return Math.Abs(error)+DigitSpan*Math.Abs(change)<TipPad;
        }
        // A released foot can retain its curvature without retaining a
        // support for pressure, branch occlusion or visual learning.
        internal double ReleasedCurve;
        double ShapeWeight {get{return RemoteWeight>0?RemoteWeight:ReleasedCurve;}}
        internal double RemoteLeft=double.NegativeInfinity,RemoteRight=double.PositiveInfinity;
        // A room crossing has two candidate supports. While the toes are
        // clear, carry the palm relative to the trunk's baseline instead
        // of following either surface as it moves through the projection.
        internal Point3D? CrossingBase;
        internal Vector3D ReleaseShift;
        public Point3D Palm {get{return BasePalm+ReleaseShift;}}
        internal Point3D BasePalm {get{
            var p=Surface(X,0,.020);
            if(CrossingBase.HasValue&&Suspension>0){
                var level=CrossingBase.Value;
                p.Y+=Suspension*(level.Y+.020-p.Y);
                p.Z+=Suspension*(level.Z-p.Z);
            }
            p.Y+=Lift;
            return p;
        }}
        Point3D RemoteCentre(double x){
            var anchor=PerchSurface.Surface(RemoteX,0);
            return new Point3D(x,anchor.Y+(x-RemoteX)*RemoteSlope-RemoteRadius,anchor.Z);
        }
        Point3D Surface(double x,double angle,double pad){
            var home=PerchSurface.Surface(x,angle,pad);home.Z+=DepthShift;
            if(ShapeWeight<=0)return home;
            double r=RemoteRadius+pad;
            var other=RemoteCentre(x)+new Vector3D(0,r*Math.Cos(angle),r*Math.Sin(angle));
            return home+(other-home)*ShapeWeight;
        }
        internal void Suspend(Point3D baseline,double rise,bool extending){
            // Follow the trunk while clear of the branch. Restore the actual
            // surface below each palm as the toes come within reach of it.
            if(Air<=0)return;
            var under=PerchSurface.Surface(X,0);
            // The landing profile already brings the unloaded foot to
            // rest. Fading a second time by height snaps the toes inward.
            double free=extending?Air:Air*AviaryGeometry.Smooth(0,DigitSpan,rise);
            Lift+=free*(baseline.Y-under.Y);
            DepthShift=free*(baseline.Z-under.Z);
            Suspension=extending?free:free*AviaryGeometry.Smooth(0,DigitSpan,Lift);
        }
        internal BranchView ProjectBranch(Vector3D eye){
            if(RemoteWeight<.99||eye.LengthSquared==0)return default(BranchView);
            return new BranchView(RemoteCentre(RemoteX),RemoteSlope,RemoteRadius,RemoteLeft,RemoteRight,eye);
        }
        internal bool BehindBranch(Point3D p,Vector3D eye){return ProjectBranch(eye).Hides(p);}
        // Distance from the palm to the cut end, on the side of this digit.
        // During a crossing the local and measured surfaces blend together.
        double EdgeRoom(int side){
            double home=PerchSurface.HalfLength-side*X;
            if(RemoteWeight<=0)return home;
            double other=side<0?X-RemoteLeft:RemoteRight-X;
            return home+(other-home)*RemoteWeight;
        }
        double Splay(int side,double u){
            double free=DigitBase*(1+.9*u);
            if((side<0)!=RightSide)return free;
            double span=Math.Min(free,InwardScale*DigitSpan);
            // Both fans gain space when one palm moves away after landing.
            // Air is zero on both sides then. Round the two slopes of min()
            // during that lift too, staying below both geometric limits.
            double width=Math.Min(TipPad*Math.Max(Air,Repositioning),InwardRoom);
            double diff=Math.Abs(InwardRoom-free);
            if(diff>=width)return span;
            double t=1-diff/width;
            return span-width*t*t*t/6;
        }
        static double Fit(double free,double room,double width,double contact){
            // Even without enough wood for a whole pad the finger retains
            // its own width. Its unsupported portion carries no pressure.
            double available=Math.Max(.5*DigitRadius,room-width);
            return free-contact*Math.Max(0,free-available);
        }
        double SupportedSpread(double width,double free,double home,double other,double contact){
            // Fitting to an interpolated cut end can sweep that edge across
            // the entire pad in one frame. Fit the two real edges separately.
            double a=Fit(free,home,width,contact*AviaryGeometry.Smooth(-DigitRadius,0,home));
            if(ShapeWeight<=0)return a;
            double b=Fit(free,other,width,contact*AviaryGeometry.Smooth(-DigitRadius,0,other));
            return a+(b-a)*ShapeWeight;
        }
        public Point3D Toe(int digit,double u){return BaseToe(digit,u)+ReleaseShift;}
        Point3D BaseToe(int digit,double u){
            int direction=digit<2?1:-1;
            int side=digit%2==0?-1:1;
            double spread=Splay(side,u),home=PerchSurface.HalfLength-side*X;
            double other=side<0?X-RemoteLeft:RemoteRight-X;
            double length=(digit%2==0?.208:.184);
            if(Lift<DigitSpan&&(home<DigitSpan+DigitRadius||ShapeWeight>0&&other<DigitSpan+DigitRadius)){
                double contact=1-AviaryGeometry.Smooth(0,DigitSpan,Lift);
                double width=DigitRadius-(DigitRadius-TipPad)*AviaryGeometry.Smooth(.40,1,u);
                spread=SupportedSpread(width,spread,home,other,contact);
                // Redirect the lost lateral reach around the wood. Estimate
                // the extra arc once from the first link, independent of u.
                double before=Splay(side,FirstJoint),after=SupportedSpread(DigitRadius,before,home,other,contact);
                double arc0=FirstJoint*length;
                length+=Math.Sqrt(arc0*arc0+(before-after)*(before+after))-arc0;
            }
            double x=X+side*spread;
            double pad=.015+(TipPad-.015)*AviaryGeometry.Smooth(.72,.96,u);
            // Once clear, an open digit curves from the palm in free
            // space. Its arc must not wrap around bark below the bird.
            var suspended=default(Point3D);
            if(Suspension>0){
                var palm=BasePalm;
                double flex=FreeBend*u,r=length/FreeBend;
                suspended=new Point3D(x,palm.Y+pad-.020-r*(1-Math.Cos(flex)),
                    palm.Z+direction*(.010+r*Math.Sin(flex)));
                if(Suspension>=1)return suspended;
            }
            double homeRadius=PerchSurface.Radius(x,0);
            double radius=homeRadius+(RemoteRadius-homeRadius)*ShapeWeight+pad;
            // Integrate a digit of fixed arc length. Thick wood reduces the
            // angle swept. On a thin twig the joint reaches its flexion limit
            // and the distal digit can stay clear of the far side.
            double closedBend=Math.Min(digit%2==0?2.65:2.42,length/radius);
            double openBend=Math.Min(FreeBend,closedBend);
            double bend=u*(openBend+(closedBend-openBend)*Grip);
            double arc=length*u;
            double along=arc*(bend<1e-6?1:Math.Sin(bend)/bend);
            double inward=along*Math.Tan(.5*bend);
            double radial=radius-inward;
            double clearance=Math.Max(0,Math.Sqrt(radial*radial+along*along)-radius);
            double rootAngle=Math.Min(.12,Math.Atan2(.010,radius));
            double angle=direction*(rootAngle+Math.Atan2(along,radial));
            var supported=Surface(x,angle,pad+clearance)+new Vector3D(0,Lift,0);
            return Suspension>0?supported+(suspended-supported)*Suspension:supported;
        }
        // Normalised pad signal at the midpoint of a fleshy link. The
        // distal claw is rigid and is not another pressure receptor.
        internal double PadSignal(Point3D a,Point3D b,double radius,out double moment){
            moment=0;
            if(Load<=0||Lift>0)return 0;
            var p=a+.5*(b-a);
            double gap=RemoteWeight>=.99?(p-RemoteCentre(p.X)).Length-RemoteRadius:PerchSurface.RadialError(p);
            if(!(gap<radius))return 0;
            gap=Math.Max(0,gap);
            double half=Math.Sqrt((radius-gap)*(radius+gap));
            double offset=p.X-X;
            double left=Math.Max(-half,-EdgeRoom(-1)-offset);
            double right=Math.Min(half,EdgeRoom(1)-offset);
            if(!(right>left))return 0;
            // Integrate a parabolic pressure profile only over actual wood.
            left/=half;right/=half;
            double area=.25*(right-left)*(3-right*right-right*left-left*left);
            double pressure=Life.Unit(Load*(1-gap/radius)*area);
            if(RemoteWeight>=.99&&pressure>0){
                // First moment of the same clipped parabola. At a cut end
                // the pad centre may lie outside the wood carrying its load.
                double middle=.5*(right+left),span=.5*(right-left);
                double sum=1-middle*middle-span*span/3;
                double centre=sum>0?middle*(1-middle*middle-span*span)/sum:middle;
                moment=pressure*(p.X-RemoteX+half*Math.Max(left,Math.Min(right,centre)));
            }
            return pressure;
        }
    }

    // Orthographic sight lines through a finite branch with a sloping axis.
    struct BranchView
    {
        readonly Point3D centre;
        readonly double slope,radius,left,right,dx,dy,dz,speed;
        internal BranchView(Point3D centre,double slope,double radius,double left,double right,Vector3D eye){
            this.centre=centre;this.slope=slope;this.radius=radius;this.left=left;this.right=right;
            dx=eye.X;dy=eye.Y-eye.X*slope;dz=eye.Z;speed=dy*dy+dz*dz;
        }
        double DistanceSquared(Point3D p){
            double enter=0,exit=double.PositiveInfinity;
            if(dx==0){
                if(p.X<left||p.X>right)return double.PositiveInfinity;
            }else{
                double a=(left-p.X)/dx,b=(right-p.X)/dx;
                enter=Math.Max(0,Math.Min(a,b));exit=Math.Max(a,b);
                if(exit<=enter)return double.PositiveInfinity;
            }
            double y=p.Y-centre.Y-(p.X-centre.X)*slope,z=p.Z-centre.Z;
            double t=speed==0?enter:Math.Max(enter,Math.Min(exit,-(y*dy+z*dz)/speed));
            y+=t*dy;z+=t*dz;return y*y+z*z;
        }
        internal bool Hides(Point3D p){return radius>0&&DistanceSquared(p)<radius*radius;}
        static bool Clip(double start,double step,double low,double high,ref double from,ref double to){
            if(step==0)return start>=low&&start<=high;
            double a=(low-start)/step,b=(high-start)/step;
            from=Math.Max(from,Math.Min(a,b));to=Math.Min(to,Math.Max(a,b));
            return from<=to;
        }
        internal int HiddenInterior(Point3D p,Vector3D delta,int divisions){
            if(radius<=0)return -1;
            double from=0,to=1;
            if(!Clip(p.X,delta.X,dx>0?double.NegativeInfinity:left,dx<0?double.PositiveInfinity:right,ref from,ref to))return -1;
            double y=p.Y-centre.Y-(p.X-centre.X)*slope,z=p.Z-centre.Z,sy=delta.Y-delta.X*slope;
            double reach=radius*Math.Sqrt(speed);
            if(!Clip(y*dz-z*dy,sy*dz-delta.Z*dy,-reach,reach,ref from,ref to)||
                !Clip(y*dy+z*dz,sy*dy+delta.Z*dz,double.NegativeInfinity,reach,ref from,ref to))return -1;
            int low=Math.Max(1,(int)Math.Floor(from*divisions)),high=Math.Min(divisions-1,(int)Math.Ceiling(to*divisions));
            // On the feasible interval the squared distance to the cylinder
            // axis along a ray is convex. Find its discrete minimum even if
            // the obscured part falls well away from the segment midpoint.
            int mid=(low+high)/2;
            if(Hides(p+delta*((double)mid/divisions)))return mid;
            while(low<high){
                mid=(low+high)/2;
                if(DistanceSquared(p+delta*((double)mid/divisions))<=DistanceSquared(p+delta*((double)(mid+1)/divisions)))high=mid;
                else low=mid+1;
            }
            return Hides(p+delta*((double)low/divisions))?low:-1;
        }
    }

    sealed class BirdMotion:AviaryGeometry
    {
        internal const double FlightYaw=52;
        public double X,BodyLead,Height,Pitch,Yaw,HeadTilt,HeadTurn,Spread,Beat,Tail,Lean,Progress;
        public double Pupil=1,Gape,Carry,ShoulderSweep;
        public bool FreeStroke;
        internal double WingPitch {get;private set;}
        internal bool RestingSupport;
        public double HeadRoll,HeadReach,Dip,FeatherLift,EyeX,EyeY,Blink,Recovery,Brake,HandBeat,Fan,Twist;
        internal double HipSupport,StanceLoad,DepthShift;
        internal double SampledAt,SupportDeflection;
        internal bool Crossing {get;private set;}
        Vector3D releaseShift;
        double freeSwing;
        public readonly FootPose[] Feet={new FootPose(),new FootPose{RightSide=true}};
        internal static double LandingBlend(double start,double end,double progress){
            // Keep the calibrated cubic through the middle three quarters
            // of flexion and load transfer. Remove its quadratic onset only
            // near rest. The correction and its first two derivatives
            // vanish where the end piece meets the original trajectory.
            double t=Clamp((progress-start)/(end-start));
            double r=Math.Min(t,1-t);
            double edge=Math.Max(0,1-8*r);
            double y=r*r*(3-2*r-3*edge*edge*edge);
            return t<=.5?y:1-y;
        }
        const double secondContact=FlightPath.SecondContact,graspInterval=FlightPath.GraspInterval;
        const double secondGripped=secondContact+graspInterval,placed=.981;
        internal const double FirstClosed=FlightPath.Contact+graspInterval;
        static double LeadingX(FlightPath path,double phase){
            return Mix(path.FirstFootX,path.TargetFootX,FlightPath.Regrip(secondGripped,placed,phase));
        }
        static double SharedRoom(double left,double right){
            return Math.Max(0,.5*(right-left)-FootPose.DigitRadius);
        }
        static double LoadFirst(FootPose f,FlightPath path,double phase,double stance,double landing){
            double secondShare=.5*LandingBlend(secondContact,secondGripped,phase);
            // Transfer load and open the toes at the first contact.
            // Allow shifts within the toe pad's thickness; larger
            // corrections travel clear of the bark on the other foot.
            double amplitude=Smooth(0,FootPose.TipPad,Math.Abs(path.FirstFootX-path.TargetFootX));
            // Small shifts can roll within the toe pad. Unload the
            // palm fully before the first positive vertical lift.
            // The much shorter release and regrip use bounded
            // acceleration throughout, after the first grasp.
            double open=Smooth(0,.5,amplitude)*(FlightPath.Regrip(.944,secondGripped,phase)
                -FlightPath.Regrip(placed,.995,phase));
            f.Load=(.5*stance+landing*(1-secondShare))*(1-open);
            // Raise and lower the palm on the two halves of the
            // step without amplifying the lateral acceleration.
            double elapsed=Math.Min(phase-secondGripped,placed-phase);
            double repositioning=Smooth(.5,1,amplitude)*FlightPath.Regrip(0,.5*(placed-secondGripped),elapsed);
            f.Lift+=.037*repositioning;
            f.Grip*=1-open;
            return repositioning;
        }
        // Once both palms have reached a stationary local branch the foot
        // depends only on the flight path and phase. Use the same mechanics
        // for contact substeps without advancing the body, clock or controls.
        internal static void LocalSupport(FootPose first,FlightPath path,double phase){
            first.X=LeadingX(path,phase);
            first.InwardRoom=SharedRoom(first.X,path.Destination+FlightPath.FootOffset);
            first.Lift=0;
            first.Grip=LandingBlend(FlightPath.Contact,FirstClosed,phase);
            first.Repositioning=LoadFirst(first,path,phase,0,first.Grip);
        }
        static double Fade(double start,double end,double progress){
            double t=Life.Unit((end-progress)/(end-start));
            return t*t*t*(10+t*(-15+6*t));
        }
        public void Sample(Bird s,double t,bool left,double vocalOpening=0,CervicalMotor torso=null){
            SampledAt=s.ObservationTime;SupportDeflection=0;
            RestingSupport=false;
            double leg=s.Room.LegProgress(s);
            Progress=s.Room.PoseProgress(leg);
            bool walking=s.Action==Act.Yuruyor||s.Action==Act.Tirmaniyor, flight=s.Action==Act.Ucuyor;
            Crossing=flight&&s.Room.Travelling;
            bool localLanding=flight&&!Crossing;
            bool freeLocal=localLanding&&!s.Room.Abroad;
            var path=flight?s.Mind.Travel.Motor.Path(s):default(FlightPath);
            // Share the unloading signal with the trunk before the feet
            // and the integrated neck joints are evaluated this frame.
            StanceLoad=flight?1-Smooth(.035,FlightPath.Push,Progress):1;
            // As the legs extend the trunk pitches about the hip joints.
            // Blend back during recovery, including when the renderer lags.
            if(localLanding){
                // Use the entire extension and recovery. The moving pitch
                // pivot has zero speed and acceleration at full extension.
                double u=Life.Unit(Progress<.84?(Progress-FlightPath.Unfold)/(.84-FlightPath.Unfold):(1-Progress)/(1-.84));
                if(Progress>.84){
                    // A first grip outside the usual stance keeps the hip
                    // pivot active longer while load passes to the other
                    // leg. Preserve both endpoints and the planted soles.
                    double wide=Life.Unit((path.TargetFootX-path.FirstFootX)/FlightPath.FootOffset);
                    u+=wide*u*(1-u);
                }
                // Move the pivot continuously from the previous posture
                // to the hips at toe-off, then release it with the swing.
                if(freeLocal&&Progress<FlightPath.DriveEnd)
                    u=Life.Unit(Progress<FlightPath.Push?Progress/FlightPath.Push:
                        (FlightPath.DriveEnd-Progress)/(FlightPath.DriveEnd-FlightPath.Push));
                HipSupport=u*u*u*(10+u*(-15+6*u));
            }else HipSupport=flight?Smooth(FlightPath.Unfold,.84,Progress)*(1-Smooth(.90,1,Progress)):0;
            double src=WorldX(s.Mind.Travel.From(s.Station)),dst=WorldX(s.Mind.Travel.To(s.Target));
            double footTravel=0;
            double travel=flight?path.Travel(Progress,out footTravel):Smooth(0,1,Progress);
            X=s.Moving?Mix(src,dst,travel):src;
            BodyLead=Crossing?s.Room.BodyLead(leg):s.Room.PerchedBalance(s.ObservationTime,s);
            var ground=PerchSurface.Surface(X,0);
            double stand=ground.Y;
            // Along a single branch, bark under the middle of a flight is
            // relevant to clearance, not a moving support for the skeleton.
            // Room crossings already compensate for the projected branch.
            var baseline=freeLocal?FlightBaseline(src,dst,path,Progress):ground;
            DepthShift=baseline.Z-ground.Z;
            double arc=flight?path.Attitude(Progress):0;
            // Advance the foot on the destination side first. Heading can
            // change independently of the two grips. Keep the step within one
            // stance width so the trailing leg can still reach its support.
            int leading=dst>src?1:0;
            int strides=Math.Max(1,(int)Math.Ceiling(Math.Abs(dst-src)/(2*FlightPath.FootOffset)));
            double cycle=travel*strides,side=left?-1:1;
            double shift=walking?Math.Sin(2*Math.PI*cycle):0;
            double stridePhase=cycle-Math.Floor(cycle);
            // Transfer weight in double support before lifting a foot. Alternate feet keep
            // their share until the returning toes have curled round the branch.
            double trailingLoad=.5+.5*Smooth(0,.03,stridePhase)-Smooth(.47,.53,stridePhase)+.5*Smooth(.97,1,stridePhase);
            double loadRight=leading==0?trailingLoad:1-trailingLoad;
            double correctionLift=flight?s.Room.LiftCorrection(leg):0;
            double flightLift=flight?path.Height(Progress)+correctionLift:0;
            double liftOff=freeLocal?path.LocalRelease(Progress):flight?FlightPath.FootRelease(Progress):0;
            releaseShift=Crossing?s.Room.ReleaseShift(s,leg,liftOff):new Vector3D();
            bool feed=s.Action==Act.Yiyor||s.Action==Act.Iciyor;
            bool planted=!s.Moving&&s.Action!=Act.Taranıyor,quiet=planted&&!feed;
            Height=baseline.Y+(flight?flightLift:walking?.025*shift*shift:planted?0:.004*Math.Sin(t*2.7));
            if(Crossing)Height+=s.Room.ReleaseRise(leg);
            Lean=walking?(2*loadRight-1)*3.1:0;
            Yaw=side*(flight?FlightYaw:54);
            // FeedingPose blends from this supported stance. Seeding it
            // with a second bend used to produce a dip before the reach.
            Pitch=flight?path.TrunkPitch(Progress,Crossing?s.Room.LaunchGrade:0):
                walking?4+2*shift:planted?0:1.1*Math.Sin(t*1.7);
            HeadRoll=0;HeadTilt=s.Action==Act.Taranıyor?-19:flight?-13*arc:0;
            HeadTurn=s.Action==Act.Izliyor?side*20:0;
            if(s.Action==Act.Taranıyor){
                double stroke=FeatherSense.Stroke(s.Elapsed+s.ObservedFraction);
                HeadTurn=(s.Mind.Feathers.ContactSide==0?-1:1)*FeatherSense.BrushTurn(stroke);
                HeadTilt=FeatherSense.BrushTilt(stroke);
            }
            double stepPhase=2*cycle-Math.Floor(2*cycle);
            HeadReach=walking?.060*(Smooth(.58,.92,stepPhase)-stepPhase)*Math.Min(1,8*Math.Sin(Math.PI*Progress)):0;
            FeatherLift=(flight||quiet?0:.0027)*(1+Math.Sin(t*2.15))+(s.Action==Act.Dinleniyor||s.Action==Act.Uyuyor?.012:0);
            if(!s.Moving&&!feed&&s.Action!=Act.Taranıyor)FeatherLift+=.023*s.Vitals.Illness;
            Spread=flight?FlightPath.WingSpread(Progress):0;
            double settling=FlightPath.WingSettling(Progress);
            // Pair the projection with the same motor signal available to
            // clearance, before the beat and neck corrections are applied.
            WingPitch=flight?Pitch:double.NaN;
            double tucked=0;ShoulderSweep=0;FreeStroke=false;
            if(flight){
                // Use the very same integrated trunk angle as the rendered
                // feathers. Advance the joint once, before estimating space.
                if(torso!=null){
                    Yaw=s.Room.SupportedYaw(Yaw,Progress,s.Moving);
                    torso.Body(this,t);
                }
                double overhead;
                double lateral=s.Room.WingOpening(s,leg,Height-stand,out overhead,WingPitch,Yaw);
                // In the flare the wrist can be clear of all obstacles while
                // already moving toward a held angle. LandingReach measures
                // this silhouette; it cannot teach the reach of a free beat.
                FreeStroke=settling==0&&lateral>=.999&&overhead>=.999;
                // A lateral obstacle limits span, not the whole shoulder stroke.
                // Keep the elbow high and the wrist flexed if there is headroom.
                tucked=(1-lateral)*overhead;
                ShoulderSweep=tucked;
                Spread*=Math.Min(overhead,lateral+.50*tucked);
            }
            Brake=flight?path.WingBraking(Progress):0;
            // Integrate a slowing stroke toward the flare. The hand lags the shoulder at reversal.
            double phase=2*Math.PI*s.Room.StrokeTurns(s,leg)-1.0;
            Recovery=(.5+.5*Math.Cos(phase))*(1-settling);
            // Keep each joint's moving centre and excursion separate so
            // clearance can account for the remainder of this downstroke.
            double centre=Mix(8,32,settling),wrist=Mix(6,17,settling);
            centre=Mix(centre,38+.47*centre,tucked);
            wrist=Mix(wrist,46+.58*wrist,tucked);
            double armAmplitude=(48-7*Brake)*(1-settling)*Mix(1,.47,tucked);
            double handAmplitude=(62-10*Brake)*(1-settling)*Mix(1,.58,tucked);
            Beat=centre+armAmplitude*Math.Sin(phase);
            HandBeat=wrist+handAmplitude*Math.Sin(phase-.54);
            Fan=Spread*(.64+.23*(1-Recovery)+.13*Brake);
            Twist=Spread*(5+19*Recovery+(12+15*path.Command)*Brake);
            Tail=flight?arc*12+16*Brake*Spread*(1-tucked):walking?-shift*3:quiet?0:1.3*Math.Sin(t*1.4);
            if(flight){
                Height+=.026*Math.Cos(phase)*path.StrokeEnvelope(Progress)*(1-settling);
                Pitch+=3.4*Math.Cos(phase-.3)*arc*(1-settling);
                HeadTilt-=2.7*Math.Cos(phase-.3)*arc*(1-settling);
                // Constrain the downstroke by the available height below the shoulders.
                // Include the free vanes behind the wrist and the hand's seven-degree droop.
                // The soles have not been placed on this frame's support
                // yet. Never reuse the previous contact for this estimate.
                var body=FeedingPose.TrunkTransform(this);
                double shoulder=Math.Min(body.Transform(P(.207,.729,.025)).Y,body.Transform(P(-.207,.729,.025)).Y);
                double surface=Math.Max(stand,PerchFurniture.Bottom+.221*PerchFurniture.Depth);
                double trailingVane=.24+.29*(1-Spread);
                double room=shoulder+s.Room.AdditionalHeight(leg)-surface-trailingVane;
                double limit=7-Math.Asin(Clamp(room/1.78))*180/Math.PI;
                // The wrist can meet the surface while the shoulder is
                // still free. Only an unimpeded pair measures free span.
                var upper=ClearStroke(Beat,limit,centre-armAmplitude,armAmplitude);
                var distal=ClearStroke(HandBeat,limit,wrist-handAmplitude,handAmplitude);
                if(upper!=Beat||distal!=HandBeat)FreeStroke=false;
                Beat=upper;HandBeat=distal;
            }
            Dip=Carry=0;
            Gape=s.Action==Act.Sesleniyor?vocalOpening:0;
            if(feed)FeedingPose.Sample(s,this);
            double supportedLoad=0,repositioning=0;
            double reachAhead=0,footDirection=side;
            const double tuckedAt=.31;
            if(Crossing)s.Room.FootApproach(s,leg,out footDirection,out reachAhead);
            for(int i=0;i<2;i++){
                var f=Feet[i];double offset=(i==0?-1:1)*FlightPath.FootOffset;
                f.X=X+offset;f.Lift=0;f.Grip=1;f.Air=0;f.Tuck=0;f.Load=.5;f.RemoteWeight=0;
                f.ReleasedCurve=0;f.RemoteUp=0;
                f.DepthShift=0;f.Suspension=0;f.CrossingBase=null;f.ReleaseShift=releaseShift;
                if(walking){
                    double j=Math.Min(strides-1,Math.Floor(cycle)),q=cycle-j;
                    double step=Clamp((q-(i==leading?.03:.53))/.44);
                    // Release the unloaded toes at the old hold. Transfer the
                    // foot with zero endpoint velocity, then grip at the new hold.
                    const double releaseEnd=.07,gripStart=.93;
                    // Settle the open palm against the branch before flexion.
                    const double settle=.02;
                    double swing=Smooth(releaseEnd+settle,gripStart-settle,step);
                    f.X=Mix(src,dst,(j+swing)/strides)+offset;
                    f.Lift=swing==1?0:.090*Math.Sin(Math.PI*swing);
                    f.Grip=1-Smooth(0,releaseEnd,step)+Smooth(gripStart,1,step);
                    f.Load=i==0?1-loadRight:loadRight;
                }else if(flight){
                    double touchdown=i==0?FlightPath.Contact:secondContact;
                    // The room path starts translating at toe-off. No toe
                    // should still carry weight as the old support slips by.
                    // Finger flexion, load and palm travel share the same
                    // zero-acceleration joins at the changes of support.
                    double landing=LandingBlend(touchdown,touchdown+graspInterval,Progress);
                    f.Grip=StanceLoad+landing;
                    const double unfold=FlightPath.Unfold;
                    f.Tuck=Smooth(.12,tuckedAt,Progress)*Fade(unfold,.84,Progress);
                    f.Air=liftOff*Fade(FlightPath.FootDescent,touchdown,Progress);
                    double lift=Progress>FlightPath.ExtensionStart?
                        path.FootHeight(Progress,touchdown)+correctionLift*f.Air:flightLift*f.Air;
                    f.Lift=Math.Max(0,lift)+.14*f.Tuck;
                    double reach=1-Fade(.65,touchdown,Progress);
                    double anchor=Crossing?X+offset+reachAhead:
                        i==0?LeadingX(path,Progress):dst+offset;
                    double freeX=Mix(src,dst,footTravel);
                    if(Crossing)freeX=Mix(src,freeX,Smooth(FlightPath.Push,.145,Progress));
                    f.X=Mix(freeX+offset-footDirection*.07*f.Tuck,anchor,reach);
                    if(freeLocal)f.Suspend(baseline,flightLift,Progress>=unfold);
                    else if(Crossing){
                        f.CrossingBase=baseline;
                        f.Suspension=Progress>=unfold?f.Air:f.Air*Smooth(0,FootPose.DigitSpan,f.Lift);
                    }
                    if(i==0){
                        // The first grip takes the landing load. The second
                        // grip shares it as the toes close, including while
                        // the first foot adjusts its position on the branch.
                        supportedLoad=f.Grip;
                        repositioning=LoadFirst(f,path,Progress,StanceLoad,landing);
                    }else f.Load=supportedLoad-Feet[0].Load;
                }
            }
            // In an interrupted flare the toes can still be curled. Their
            // posture alone cannot supply weight on the replacement leg.
            if(Crossing&&leg<FlightPath.Contact&&Progress>=FlightPath.Contact)
                Feet[0].Load=Feet[1].Load=0;
            if(Crossing)s.Room.ReleaseToes(this,leg);
            // Share the gap between palms. Only the two facing digits of each
            // foot need to narrow their fan. Keep the outside grip intact.
            Feet[0].InwardRoom=Feet[1].InwardRoom=localLanding?SharedRoom(Feet[0].X,Feet[1].X):double.PositiveInfinity;
            Feet[0].Repositioning=Feet[1].Repositioning=repositioning;
            freeSwing=freeLocal&&Progress>FlightPath.Push&&Progress<tuckedAt?
                Smooth(0,FootPose.TipPad,flightLift)*(1-Smooth(FlightPath.DriveEnd,tuckedAt,Progress)):0;
            FitRelease();
        }
        // Re-evaluate the same unconstrained displacement after the slope
        // and the integrated trunk angle are available. Never accumulate it.
        internal void FitRelease(){
            if(freeSwing>0){
                // A turn from the previous posture can outlast the push.
                // Let each unloaded leg draw in its own palm and digits.
                // Keep the trunk on the flight path and start from the
                // unshifted palm every time the joints are re-evaluated.
                var trunk=FeedingPose.TrunkTransform(this);
                const double margin=.5*FootPose.TipPad;
                for(int f=0;f<2;f++){
                    var foot=Feet[f];
                    foot.ReleaseShift=new Vector3D();
                    if(foot.Load>0||foot.Air<=0)continue;
                    var gap=trunk.Transform(FootPose.Hip(f))-foot.BasePalm;
                    double length=gap.Length,excess=length-(2*FootPose.LegLink-margin);
                    if(excess>0){
                        // Cubic onset, approaching full extension from below.
                        double correction=excess*(1-margin/Math.Sqrt(margin*margin+excess*excess));
                        foot.ReleaseShift=gap*(freeSwing*correction/length);
                    }
                }
                return;
            }
            double size=releaseShift.LengthSquared;
            if(!(size>0))return;
            var body=FeedingPose.TrunkTransform(this);
            // Intersect the actual displacement ray with both leg reach
            // spheres. A shift toward a hip need not be shortened merely
            // because the unshifted leg is almost straight.
            const double span=2*FootPose.LegLink;
            double ratio=1.5;
            for(int i=0;i<2;i++){
                var d=Feet[i].BasePalm-body.Transform(FootPose.Hip(i));
                if((d+1.5*releaseShift).LengthSquared<=span*span)continue;
                double along=Vector3D.DotProduct(d,releaseShift);
                double disc=along*along+size*(span*span-d.LengthSquared);
                double limit=(Math.Sqrt(Math.Max(0,disc))-along)/size;
                ratio=Math.Min(ratio,Math.Max(0,limit));
            }
            // The cubic reaches unity with zero slope at 1.5. Its
            // initial slope limits travel to the available extension.
            double gain=ratio*(1-4*ratio*ratio/27);
            Feet[0].ReleaseShift=Feet[1].ReleaseShift=releaseShift*gain;
        }
        static Point3D FlightBaseline(double src,double dst,FlightPath path,double phase){
            // Interpolate height and depth between load-bearing points with
            // zero endpoint speed and acceleration. Keep the learned miss
            // through first contact, then absorb it over the support phase.
            var first=PerchSurface.Surface(path.FirstFootX+FlightPath.FootOffset,0);
            if(phase<FlightPath.Contact){
                var start=PerchSurface.Surface(src,0);
                return start+(first-start)*FlightPath.SupportBlend(FlightPath.Push,FlightPath.Contact,phase);
            }
            var end=PerchSurface.Surface(dst,0);
            return first+(end-first)*FlightPath.SupportBlend(FlightPath.Contact,1,phase);
        }
        // Keep some motion at the bottom of a shortened beat. The
        // shortened arc starts at the surface and retains a fraction of
        // the intended angular excursion, including the wrist's phase lag.
        internal static double ClearStroke(double requested,double limit,double minimum,double amplitude){
            const double retained=.2;
            double missing=limit-minimum,travel=requested-minimum;
            double gap=missing-(1-retained)*travel;
            // Blend over half the missing angle with a reserve for a
            // grazing stroke. Integrating smoothstep gives the two arcs
            // matching position, speed and acceleration at both joins.
            double radius=Math.Sqrt(.25*missing*missing+retained*retained*amplitude*amplitude);
            if(gap<=-radius)return requested;
            if(gap>=radius)return limit+retained*travel;
            double t=.5+.5*gap/radius;
            return requested+radius*t*t*t*(2-t);
        }
    }
}
