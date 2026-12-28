using System;
using System.Linq;

namespace Tunek
{
    // A takeoff snapshot keeps the body and controller in the same context until contact.
    public sealed class FlightPlan
    {
        public Place From, To;
        public double Fatigue, Mass, Command;
        public double? FromGrip,ToGrip;
        // A projected collision can alter the first foothold even if the
        // last frame is free. Keep this with the flight across an autosave.
        public bool ContactDeflected;
        public bool ShouldSerializeContactDeflected(){return ContactDeflected;}
        internal double Start {get{return FromGrip??Life.X(From);}}
        internal double End {get{return ToGrip??Life.X(To);}}
        internal static FlightPlan Capture(Bird bird,Place to)
        {
            return new FlightPlan {From=bird.Station,To=to,FromGrip=bird.Mind.Travel.RestGrip,
                ToGrip=bird.Mind.Travel.GoalGrip,Fatigue=bird.Fatigue,Mass=bird.Mass};
        }
        internal bool Matches(Bird bird){return bird.Station==From&&bird.Target==To&&bird.Action==Act.Ucuyor;}
        internal bool SameGrips(TravelLearning travel){
            return Math.Abs(Start-travel.From(From))<1e-8&&Math.Abs(End-travel.To(To))<1e-8;
        }
        internal bool Valid()
        {
            return Enum.IsDefined(typeof(Place),From)&&Enum.IsDefined(typeof(Place),To)&&
                TravelLearning.ValidGrip(FromGrip)&&TravelLearning.ValidGrip(ToGrip)&&Math.Abs(End-Start)>1e-8
                &&Fatigue>=0&&Fatigue<=1&&Mass>0&&Mass<1000&&Command>=-.32&&Command<=.32;
        }
    }

    public sealed class FlightMotor
    {
        public double[] BrakeWeights=new double[24];
        public LandingReach Reach=new LandingReach();
        public WingSpanMemory Wings=new WingSpanMemory();
        public double[] MissWeights=new double[24];
        public int Landings;
        public FlightPlan Pending;

        // The life clock integrates whole seconds. A short same-branch
        // transfer fits in one tick. Leave the initial effort priors in
        // TravelLearning alone: actual costs are observed after arrival.
        internal static int ResidentSeconds(double span){
            double distance=Math.Abs(AviaryGeometry.WorldX(span)-AviaryGeometry.WorldX(0));
            return (int)Math.Ceiling(.40+distance/4.2);
        }

        // Local receptive fields overlap across fatigue, carried mass, span and perch rise.
        // Their activities sum to one, so interpolation stays bounded in unfamiliar conditions.
        static double[] Activities(FlightPlan plan)
        {
            double load=Life.Unit((plan.Mass-355)/55);
            double span=Life.Unit((Math.Abs(plan.End-plan.Start)-.05)/.49);
            double rise=Life.Unit(.5+FlightPath.Rise(plan)/.22);
            var activity=new double[24];
            for(int i=0;i<activity.Length;i++){
                double fatigue=Math.Max(0,1-Math.Abs(2*plan.Fatigue-i/8));
                activity[i]=fatigue*((i&4)==0?1-load:load)*((i&2)==0?1-span:span)*((i&1)==0?1-rise:rise);
            }
            return activity;
        }
        internal void Launch(Bird bird)
        {
            var plan=FlightPlan.Capture(bird,bird.Target);
            var activity=Activities(plan);
            for(int i=0;i<activity.Length;i++)plan.Command+=activity[i]*BrakeWeights[i];
            plan.Command=Math.Max(-.32,Math.Min(.32,plan.Command));
            Pending=plan;
        }
        internal double ExpectedMiss(Bird bird,Place goal)
        {
            if(Landings==0||Math.Abs(bird.Mind.Travel.From(bird.Station)-bird.Mind.Travel.To(goal))<1e-8)return 0;
            var activity=Activities(FlightPlan.Capture(bird,goal));
            double prediction=0;
            for(int i=0;i<activity.Length;i++)prediction+=activity[i]*MissWeights[i];
            return prediction;
        }
        internal void Deflected(Bird bird,double phase){
            if(Pending!=null&&Pending.Matches(bird)&&phase>=FlightPath.FootDescent&&
                phase<=FlightPath.Contact+FlightPath.GraspInterval)Pending.ContactDeflected=true;
        }
        internal void Complete(Bird bird)
        {
            var plan=Pending;Pending=null;
            if(plan==null||!plan.Matches(bird)||bird.Elapsed<bird.Duration)return;
            // This model estimates braking error on an unforced foothold.
            // Keep the command in force until arrival, but never train its
            // error from a substituted grip or a displacement under load.
            if(plan.ContactDeflected||!plan.SameGrips(bird.Mind.Travel))return;
            var path=new FlightPath(plan);
            if(Math.Abs(path.Destination-path.Source)<1e-8)return;
            double error=(path.FirstFootX-path.TargetFootX)/(path.Destination-path.Source);
            var activity=Activities(plan);
            double power=activity.Sum(a=>a*a);
            double peak=activity.Max();
            double rate=.65*bird.Traits.LearningRate;
            for(int i=0;i<activity.Length;i++){
                BrakeWeights[i]=Math.Max(-.32,Math.Min(.32,BrakeWeights[i]+rate*error*activity[i]/power));
                MissWeights[i]+=.45*activity[i]/peak*(Math.Abs(error)-MissWeights[i]);
            }
            if(Landings<1000000000)Landings++;
        }
        internal FlightPath Path(Bird bird)
        {
            if(bird.Room.Travelling)return bird.Room.CrossingPath;
            var plan=Pending;
            return new FlightPath(plan!=null&&plan.Matches(bird)?plan:FlightPlan.Capture(bird,bird.Target));
        }
        public bool Valid()
        {
            return Reach!=null&&Reach.Valid()&&Wings!=null&&Wings.Valid()&&BrakeWeights!=null&&BrakeWeights.Length==24&&BrakeWeights.All(w=>w>=-.32&&w<=.32)
                &&MissWeights!=null&&MissWeights.Length==24&&MissWeights.All(w=>w>=0&&w<=.2)
                &&Landings>=0&&Landings<=1000000000&&(Pending==null||Pending.Valid());
        }
    }

    // Integrate forward acceleration and braking. The first foot can reach beyond the
    // intended grip point; the support phase then absorbs the remaining momentum.
    struct FlightPath
    {
        // Extension begins as the wings settle. FootDescent is the
        // later handoff from the body frame to the landing surface.
        internal const double ExtensionStart=.78,SecondContact=.887;
        internal const double Push=.09, FootDescent=.81, Contact=.865, GraspInterval=.075, FootOffset=.105;
        // Ease the rate of travel with a trapezoid of acceleration.
        // On the first half, its area is the peak speed, and its centroid
        // is rise/2. This keeps the midpoint at half travel. Reverse the
        // profile on the other half so both ends meet rest at zero acceleration.
        static double SmoothTransfer(double t,double rise,double ramp=.04){
            if(t<=0)return 0;
            if(t>=1)return 1;
            double accel=1/((1-rise)*(rise-ramp));
            double u=Math.Min(t,1-t),s=rise-u;
            double blend;
            if(u<ramp)blend=accel*u*u*u/(6*ramp);
            else if(s>=ramp)blend=accel*(u*(u-ramp)*.5+ramp*ramp/6);
            else{
                blend=(u-.5*rise)/(1-rise);
                if(s>0)blend+=accel*s*s*s/(6*ramp);
            }
            return t<=.5?blend:1-blend;
        }
        // Begin folding halfway between the two touchdown times. Mirror
        // that span for takeoff, preserving the previous half-open instant.
        internal const double FoldWing=(Contact+SecondContact)*.5,OpenWing=1-FoldWing;
        internal static double WingSpread(double pose){
            return SmoothTransfer(Math.Min(pose,1-pose)/OpenWing,.30);
        }
        // Match cubic smoothstep's midpoint and peak rate of 1.5 while
        // joining a stationary support with zero speed and acceleration.
        internal static double SupportBlend(double start,double end,double pose){
            return SmoothTransfer((pose-start)/(end-start),1.0/3);
        }
        // The brief adjustment made after both grips needs a wider
        // constant-speed interval. With these ramps the unit peak rate is
        // 1/.76 and peak acceleration 1/(.76*.225), both below the old
        // cubic's 1.5 and 6. This is separate from the first grasp cue.
        internal static double Regrip(double start,double end,double pose){
            return SmoothTransfer((pose-start)/(end-start),.24,.015);
        }
        // The stroke is still moving as the wing starts to settle. A step
        // in blend acceleration would multiply the entire remaining joint
        // excursion. Keep the existing endpoints, midpoint and integrated
        // blend, with zero rate and acceleration at both joins.
        internal static double WingSettling(double pose){
            return SupportBlend(ExtensionStart,.94,pose);
        }
        internal double WingBraking(double pose){
            double start=.61-.15*Command,end=.86-.04*Command;
            return SupportBlend(start,end,pose);
        }
        const double BrakeStart=.42,BrakeEnd=.90,BrakeArea=1-(BrakeStart+BrakeEnd)*.5;
        internal const double TransferStart=Push+BrakeEnd*(Contact-Push);
        const double NominalBrake=.84, NominalRange=.92-BrakeArea*NominalBrake;
        internal readonly double Source,Destination,Brake,Command;
        readonly double apex;
        readonly bool crossing;
        static double Top(double x){return PerchSurface.Surface(AviaryGeometry.WorldX(x),0).Y;}
        internal static double Rise(FlightPlan plan){return Top(plan.End)-Top(plan.Start);}
        internal FlightPath(FlightPlan plan,double? crossingSpan=null)
        {
            Source=AviaryGeometry.WorldX(plan.Start);Destination=AviaryGeometry.WorldX(plan.End);
            crossing=crossingSpan.HasValue;
            Command=plan.Command;
            double authority=380/Math.Max(1,plan.Mass)*(1-.14*plan.Fatigue)*(1+.36*Rise(plan));
            Brake=Math.Max(.64,Math.Min(.98,NominalBrake*(1+Command)*authority));
            double distance=Destination-Source;
            if(!crossing&&Math.Abs(distance)>1e-8){
                // A fixed relative miss on a long hop can put the first palm
                // beyond the other foot. Bound the realised impulse, not the
                // stored command. Range, contact and feedback then agree.
                double room=FootOffset;
                if((Brake-NominalBrake)*distance>0){
                    // Outward error on the leftmost foot also needs room for
                    // its outside digits at the cut end of the branch.
                    double edge=Destination-FootOffset+PerchSurface.HalfLength-FootPose.DigitSpan;
                    room=Math.Min(room,Math.Max(0,edge));
                }
                double limit=room*NominalRange/(BrakeArea*Math.Abs(distance));
                Brake=NominalBrake+Math.Max(-limit,Math.Min(limit,Brake-NominalBrake));
            }
            // Clearance over solids is added separately by the room solver.
            // Changing local station labels cannot add altitude to a crossing.
            double span=crossingSpan??Math.Abs(Destination-Source);
            apex=crossing ? .48 : .48+.105*span;
            if(span>0||crossing)apex=Math.Min(apex,.115+.34*span);
        }
        static double RampArea(double u,double start,double end)
        {
            if(u<=start)return 0;
            if(u>=end)return u-(start+end)*.5;
            double q=(u-start)/(end-start);
            return (end-start)*q*q*q*(1-.5*q);
        }
        double Range(double u){return (RampArea(u,0,.16)-Brake*RampArea(u,BrakeStart,BrakeEnd))/NominalRange;}
        internal double TargetFootX {get{return Destination-FootOffset;}}
        internal double FirstFootX {get{return crossing?TargetFootX:Source+(Destination-Source)*Range(1)-FootOffset;}}
        // Horizontal leg impulse in units of path length per airborne phase.
        // The feet remain planted through the forward shift of the torso.
        internal const double ReleaseRate=.70;
        double ReleaseLead {get{
            return Math.Min(.5*ReleaseRate*Push/(Contact-Push),
                .8*FootOffset/Math.Max(FootOffset,Math.Abs(Destination-Source)));
        }}
        // The leg must keep up with both components of takeoff speed.
        // Budget one leg span of travel with a pad thickness in reserve
        // at each end. Faster departures need an earlier pickup.
        double LiftSpan {get{
            double vx=2*ReleaseLead*(Destination-Source)/Push,vy=4*apex/(Contact-Push);
            const double reach=2*(FootPose.LegLink-FootPose.TipPad);
            return Math.Min(ReleaseEnd-Push,reach/Math.Sqrt(vx*vx+vy*vy));
        }}
        internal double LocalRelease(double p){
            if(p<=Push)return 0;
            if(p>=ReleaseEnd)return 1;
            double q=Life.Unit((p-Push)/LiftSpan);
            // Height already vanishes at release. A quadratic onset keeps
            // the palm's acceleration at zero there. Both derivatives of
            // the multiplier vanish when the leg catches up.
            return Life.Unit(q*q*(6+q*(-8+3*q)));
        }
        internal double Travel(double p)
        {
            double swing;
            return Travel(p,out swing);
        }
        internal double Travel(double p,out double swing)
        {
            // The room already translates the whole body along its path.
            // Move the local drawing origin only while both feet are clear.
            if(crossing)return swing=AviaryGeometry.Smooth(Push,FootDescent,p);
            double lead=ReleaseLead;
            if(p<=0)return swing=0;
            if(p>=1)return swing=1;
            double u=(p-Push)/(Contact-Push);
            double tilt=2*lead*(Contact-Push)/Push+3*lead;
            if(p<DriveEnd)return Launch(p,lead,tilt,out swing);
            // Keep the free foot on its approach tangent as the trunk slows.
            // The gap between palms also determines the space available to
            // the inner toes of the foot that is already bearing weight.
            if(p<Contact){
                swing=Range(u)+(lead+tilt*u)*(1-u)*(1-u)*(1-u);
                if(p<=TransferStart)return swing;
            }else{
                double v=(p-Contact)/(1-Contact);
                double velocity=(1-Brake)/NominalRange*(1-Contact)/(Contact-Push);
                // The trailing palm is still off the wood. At first contact
                // Range is linear and the release correction vanishes to
                // third order, so its incoming acceleration is zero.
                swing=FreeSegment(v,1,Range(1),velocity,0,1,0,0);
            }
            return Settle(p,lead,tilt,swing);
        }

        // Two quintics share an acceleration at the change of support.
        // Matching jerk there minimises integrated squared jerk for a
        // fixed position and speed. Used for translation and rotation.
        static double SupportAcceleration(double span,double lead,double v,double end,double speed,double accel){
            double left=60*lead-36*v;
            double right=60*(end-lead)/(span*span*span)-(36*v+24*speed)/(span*span)+3*accel/span;
            return (right-left)/(9*(1+1/span));
        }
        static double FreeSegment(double t,double span,double lead,double v,double a,double end,double speed,double accel){
            double z=t*span;
            double dx=end-lead-span*(v+.5*a*span);
            double dv=span*(speed-v-a*span),da=span*span*(accel-a);
            return lead+z*(v+.5*a*z)+t*t*t*(10*dx-4*dv+.5*da+
                t*(-15*dx+7*dv-da+t*(6*dx-3*dv+.5*da)));
        }

        // Finish the handoff from the legs when the launch pitch fades.
        // This lies on the linear part of Range, before braking starts.
        internal const double DriveEnd=.25;
        double Launch(double p,double lead,double tilt,out double swing){
            // Work in units of one supported push. At the end, match the
            // distance and first two derivatives of the free-flight path.
            const double scale=Push/(Contact-Push),span=(DriveEnd-Push)/Push;
            const double u=(DriveEnd-Push)/(Contact-Push),s=1-u;
            double offset=lead+tilt*u;
            double end=Range(u)+offset*s*s*s;
            double speed=scale*(1/NominalRange+tilt*s*s*s-3*offset*s*s);
            double accel=scale*scale*6*s*(offset-tilt*s);

            double v=2*lead;
            double a=SupportAcceleration(span,lead,v,end,speed,accel);
            if(p<Push){
                swing=0;
                double q=p/Push;
                return q*q*q*(lead*(2-q)+.5*a*(1-q)*(1-q));
            }
            double body=FreeSegment((p-Push)/(DriveEnd-Push),span,lead,v,a,end,speed,accel);
            // Spend one interval lifting and one swinging forward.
            // Start the palm at rest and cancel its horizontal lag,
            // relative speed and relative acceleration by DriveEnd.
            double carry=2*LiftSpan;
            swing=body;
            if(p-Push<carry){
                double r=carry/Push;
                double f=(p-Push)/carry,s1=1-f;
                swing-=s1*s1*s1*(lead+f*(3*lead+r*v+f*(6*lead+3*r*v+.5*r*r*a)));
            }
            return body;
        }

        // Keep the learned first foothold. Distribute the horizontal
        // deceleration over the last part of the approach and the transfer
        // onto both feet, instead of changing force at the instant of touch.
        double Settle(double p,double lead,double tilt,double approach){
            // Time in units of one support phase, with contact at zero.
            const double hold=1-Contact,scale=hold/(Contact-Push),r=(1-BrakeEnd)/scale;
            double time=(p-Contact)/hold,miss=Range(1)-1;
            double incoming=(1-Brake)*scale/NominalRange;
            // After BrakeEnd the range term is linear. The only remaining
            // third and fourth derivatives come from the release correction.
            double jerk=-6*(lead+tilt)*scale*scale*scale;
            double snap=-24*tilt*scale*scale*scale*scale;

            // Two quintics share contact speed and acceleration. Matching
            // their next two derivatives minimizes integrated squared jerk
            // with the observed foothold and the final rest point fixed.
            const double vv=192*(1+1/(r*r*r)),va=36*(1-1/(r*r)),aa=9*(1+1/r);
            const double determinant=vv*aa-va*va;
            double x=snap+192*incoming/(r*r*r)-360*miss;
            double y=-jerk-36*incoming/(r*r)-60*miss;
            double speed=(x*aa-y*va)/determinant,accel=(y*vv-x*va)/determinant;

            // A short landing can otherwise draw the body backwards before
            // the first toe arrives. Keep the middle Bernstein coefficient
            // of approach velocity nonnegative. On that boundary the next
            // two are bound-speed and speed, so solve on [0,bound].
            double bound=3*incoming+jerk*r*r/12;
            if(2*speed-r*accel/4>bound){
                const double k=8/r;
                double b=4*bound/r;
                speed=Math.Max(0,Math.Min(bound,(x+k*y+(va+k*aa)*b)/(vv+2*k*va+k*k*aa)));
                accel=k*speed-b;
            }
            if(time<0){
                double t=1+time/r;
                return approach+t*t*t*time*((4-3*t)*(speed-incoming)+.5*time*accel);
            }
            double s=1-time;
            return 1+s*s*s*(miss+time*(3*miss+speed+time*(6*miss+3*speed+.5*accel)));
        }
        internal double Airborne(double p)
        {
            double u=Life.Unit((p-Push)/(Contact-Push));
            return 4*u*(1-u);
        }
        // The squared arc alone starts and ends with a step in vertical
        // acceleration. Give it a third-order onset on the airborne side
        // only. Rejoin the original beat with two matching derivatives.
        internal double StrokeEnvelope(double p)
        {
            double distance=Math.Min(p-Push,Contact-p);
            if(distance<=0)return 0;
            double arc=Airborne(p);
            double remaining=Math.Max(0,1-distance/GraspInterval);
            return arc*arc*(1-remaining*remaining*remaining);
        }
        internal const double ReleaseEnd=.17;
        internal static double FootRelease(double pose){
            return AviaryGeometry.Smooth(Push,ReleaseEnd,pose);
        }
        // Connect the angular envelope to each supported phase over
        // one grasp interval. At either end match angle, angular speed
        // and acceleration to the unmodified parabola or to rest.
        internal double Attitude(double p)
        {
            const double half=.5*GraspInterval,h=half/(Contact-Push);
            double distance=Math.Min(p-Push,Contact-p);
            if(distance<=-half)return 0;
            if(distance>=half)return Airborne(p);
            double t=.5+.5*distance/half;
            return 4*h*t*t*t*(2-t+h*(2-5*t+2*t*t));
        }
        // Work from the supported end towards free flight. Preserve
        // the angle and angular speed at both toe-off and first contact.
        internal const double Unfold=.62;
        const double CruisePitch=32;
        static double SupportedPitch(double p,double release,double end,double offset){
            if(p<=0)return 0;
            const double flight=Contact-Push,h=.5*GraspInterval/flight;
            double span=(end-release)/release,u=(end-release)/flight;
            // Attitude and its slope at the midpoint of the rounded
            // transition. Derivatives use the supported interval as unit.
            double support=offset+.75*h*CruisePitch;
            double v=2*CruisePitch*(1-.375*h)*release/flight;
            double angle=4*CruisePitch*u*(1-u),speed=4*CruisePitch*(1-2*u)*release/flight;
            double accel=-8*CruisePitch*release*release/(flight*flight);
            double a=SupportAcceleration(span,support,v,angle,speed,accel);
            if(p<release){
                double q=p/release,s=1-q;
                return q*q*q*(support+s*(3*support-v+s*(6*support-3*v+.5*a)));
            }
            return FreeSegment((p-release)/(end-release),span,support,v,a,angle,speed,accel);
        }
        internal double TrunkPitch(double p,double launchGrade=0){
            // On a steep departure the legs drive more upward than forward.
            // Reduce just the forward lean at toe-off, by at most half.
            // Refit both sides of the push to keep the angular velocity
            // continuous and regain the same cruise angle and speed.
            if(p<DriveEnd)return SupportedPitch(p,Push,DriveEnd,10*(1-.5*launchGrade*launchGrade));
            if(p>Unfold)return SupportedPitch(1-p,1-Contact,1-Unfold,-19);
            return CruisePitch*Attitude(p);
        }

        // Join the parabolic descent to the landing lift over one
        // grasp interval, ending well before LandingStart. The quintic
        // matches height, speed and acceleration at both ends. Starting
        // one third of the interval early keeps the lift nonnegative.
        static double LandingLift(double u){
            const double width=GraspInterval/(Contact-Push),start=Ramp-width/3;
            const double q=(2.0/3)*width/(1-Ramp);
            if(u<=start)return 0;
            if(u>=start+width)return Level*AviaryGeometry.Smooth(Ramp,1,u);
            double t=(u-start)/width;
            return Level*q*q*t*t*t*(.75+2.5*q+t*(4.5-6*q+t*(-2.25+1.5*q)));
        }
        internal double Height(double p)
        {
            if(p<Push){
                if(p<=0)return 0;
                // Start at rest with zero vertical acceleration. In push
                // time the free arc starts at zero height, slope onset and
                // curvature -2*ratio*onset. Scale compression with lift.
                const double ratio=Push/(Contact-Push);
                double q=p/Push,remaining=1-q;
                double onset=4*apex*ratio;
                // The quintic determined by the six end conditions peaks
                // at 4.00 times onset in normalized acceleration. A term
                // with triple zeros at both ends balances the two peaks
                // (-3.15 and +3.09) without moving the release point.
                double balance=remaining*remaining*(9*remaining-2);
                return -onset*q*q*q*remaining*(1+(3+ratio)*remaining+balance);
            }
            if(p<LandingStart){
                double u=(p-Push)/(Contact-Push);
                return apex*4*u*(1-u)+LandingLift(u);
            }
            if(p>=1)return 0;
            double h,b,c,pin;
            LandingCoefficients(out h,out b,out c,out pin);
            double t=(p-LandingStart)/LandingSpan,s=1-t;
            double free=s*s*s*(h+t*(b+t*c));
            double r=2*Math.Min(t,s);
            return free+pin*r*r*r*(20+r*(-25+8*r))/3;
        }
        // Braking spans equal intervals before and after the first grip.
        const double Level=.055,Ramp=.62;
        const double LandingStart=Contact-(1-Contact),LandingSpan=1-LandingStart;
        void LandingCoefficients(out double h,out double b,out double c,out double pin){
            // Incoming height, velocity and acceleration in the time frame
            // of the whole braking interval. The incoming lift uses smoothstep.
            const double u0=(LandingStart-Push)/(Contact-Push),du=LandingSpan/(Contact-Push);
            const double q0=(u0-Ramp)/(1-Ramp),dq=du/(1-Ramp);
            h=4*apex*u0*(1-u0)+Level*q0*q0*(3-2*q0);
            double speed=4*apex*(1-2*u0)*du+6*Level*q0*(1-q0)*dq;
            double accel=-8*apex*du*du+6*Level*(1-2*q0)*dq*dq;

            // Quintic Hermite curve to rest. A symmetric correction pins
            // the contact height without changing either endpoint. Its first
            // and third derivatives vanish at the join, so the two quintics
            // match through the fourth derivative and minimize squared jerk.
            b=3*h+speed;c=6*h+3*speed+.5*accel;
            pin=Level-.125*(h+.5*b+.25*c);
        }

        // At the onset of the flare the palm leaves the moving body
        // baseline. Match the height and both time derivatives there.
        // Each foot must finish at rest on its own contact surface.
        internal double FootHeight(double p,double contact){
            if(p<=ExtensionStart)return Height(p);
            if(p>=contact)return 0;
            const double u=(ExtensionStart-LandingStart)/LandingSpan,s=1-u,r=2*u;
            double h,b,c,pin;
            LandingCoefficients(out h,out b,out c,out pin);
            // Differentiate the incoming branch (r = 2u), including the
            // correction which fixes the body's height at first contact.
            double q=h+u*(b+u*c),dq=b+2*u*c;
            double y=s*s*s*q+pin*r*r*r*(20+r*(-25+8*r))/3;
            double v=s*s*(s*dq-3*q)+2*pin*r*r*(60+r*(-100+40*r))/3;
            double a=2*s*(s*s*c-3*s*dq+3*q)+4*pin*r*(120+r*(-300+160*r))/3;
            // Rescale velocity and acceleration to the remaining flight
            // time. The triple zero also removes any residual acceleration.
            double duration=contact-ExtensionStart,dt=duration/LandingSpan;
            double t=(p-ExtensionStart)/duration,z=(contact-p)/duration;
            return z*z*z*(y+t*(3*y+dt*v+t*(6*y+3*dt*v+.5*dt*dt*a)));
        }
    }
}
