using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // At low refresh rates a palm may close and begin a correction between
    // two frames. Integrate only the already loaded foot on a fixed branch.
    // A crossing or a moving support requires actual measurements instead.
    sealed class LocalClosure
    {
        readonly FootPose first=new FootPose();
        readonly double[] pads=new double[GripMemory.Pads];
        FlightPlan previous;
        double phase,firstX,endX;
        static readonly double lastPartial=PartialPhase();
        static double PartialPhase(){
            // Find the last usable angle on the same monotone flexion curve
            // as the toes. Stay on the measured side of the cutoff.
            double lo=FlightPath.Contact,hi=BirdMotion.FirstClosed;
            for(int i=0;i<44;i++){
                double mid=.5*(lo+hi);
                if(BirdMotion.LandingBlend(FlightPath.Contact,BirdMotion.FirstClosed,mid)<=LandingTrace.LastFlexion)lo=mid;
                else hi=mid;
            }
            return lo;
        }
        internal void Clear(){previous=null;}
        bool Aligned(FootPose foot){
            return !foot.RightSide&&foot.RemoteWeight==0&&foot.Suspension==0&&foot.DepthShift==0&&
                foot.ReleaseShift.LengthSquared==0&&foot.Air==0&&foot.Tuck==0&&
                Math.Abs(foot.X-first.X)<1e-9&&Math.Abs(foot.Grip-first.Grip)<1e-9&&
                Math.Abs(foot.Load-first.Load)<1e-9&&Math.Abs(foot.Lift-first.Lift)<1e-9&&
                Math.Abs(foot.InwardRoom-first.InwardRoom)<1e-9&&Math.Abs(foot.Repositioning-first.Repositioning)<1e-9;
        }
        void Step(LandingTrace trace,LandingTouch map,FlightPath path,double at,double now){
            if(!trace.TrackingFirst)return;
            BirdMotion.LocalSupport(first,path,at);
            PlantarSense.ReadPads(first,pads,0);
            trace.AdvanceGrip(map,first,pads,now);
        }
        internal void Advance(Bird bird,BirdMotion pose,LandingTrace trace,double before,double now){
            var travel=bird.Mind.Travel;
            var plan=travel.Motor.Pending;
            double p=pose.Progress;
            if(plan==null||!plan.Matches(bird)||bird.Duration<1||pose.Crossing||!bird.Room.CanReachHome||
                !(p>=FlightPath.SecondContact&&p<=1)||plan.ContactDeflected||!plan.SameGrips(travel)||
                !(Math.Abs(p-bird.Room.LegProgress(bird))<=1e-9)){Clear();return;}
            if(previous==null&&p>=BirdMotion.FirstClosed)return;
            var path=new FlightPath(plan);
            BirdMotion.LocalSupport(first,path,p);
            // Inner toe spread also depends on the other palm's anchor.
            if(!Aligned(pose.Feet[0])||!(Math.Abs(pose.Feet[1].X-(path.Destination+FlightPath.FootOffset))<1e-9)){
                Clear();return;
            }
            bool same=previous==plan&&firstX==path.FirstFootX&&endX==path.Destination;
            if(now==before){
                if(!same||phase!=p)Clear();
                return;
            }
            // Do not infer the start of contact, fill a clock gap or reuse
            // a landing from a different plan. No pressure is interpolated.
            if(same&&phase<p&&Math.Abs(now-before-(p-phase)*bird.Duration)<=SensoryTrace.TimeTolerance){
                var map=travel.Touchdowns[0];
                if(phase<lastPartial&&p>lastPartial)
                    Step(trace,map,path,lastPartial,before+(lastPartial-phase)*bird.Duration);
                if(phase<BirdMotion.FirstClosed&&p>BirdMotion.FirstClosed)
                    Step(trace,map,path,BirdMotion.FirstClosed,before+(BirdMotion.FirstClosed-phase)*bird.Duration);
            }
            previous=p<BirdMotion.FirstClosed?plan:null;
            firstX=path.FirstFootX;endX=path.Destination;phase=p;
        }
    }

    // Two feet, four digits per foot, three soft pads per digit. A new
    // observation replaces a snapshot. Frames never count as repetitions.
    internal sealed class PlantarSense
    {
        readonly double[] signals=new double[2*4*3];
        readonly double[] palmX=new double[2];
        readonly GripTransfer[] steps={new GripTransfer(),new GripTransfer()};
        readonly LocalClosure closure=new LocalClosure();
        internal readonly PlantarAfferents Afferents=new PlantarAfferents();
        internal readonly GripContinuity Continuity=new GripContinuity();
        internal readonly GripIntervalTrace ClosureTiming=new GripIntervalTrace();
        internal readonly LandingTrace Landing=new LandingTrace();
        internal readonly PosturalSense Posture=new PosturalSense();
        double stamp=double.NegativeInfinity;
        double scoredAt=double.NegativeInfinity,error;
        internal double? Expected(int foot,int digit,int pad){return steps[foot].Expected(digit*3+pad);}
        internal double? RecentError(double now){
            return Current(now)&&now>=scoredAt&&now-scoredAt<=3?(double?)error:null;
        }
        internal void Clear(){
            ClearContacts();Posture.Clear();Continuity.Clear();
        }
        void ClearContacts(){
            stamp=scoredAt=double.NegativeInfinity;
            Landing.Clear();closure.Clear();Afferents.Clear();ClosureTiming.Clear();
            foreach(var step in steps)step.Clear();
            palmX[0]=palmX[1]=double.NaN;
            Array.Clear(signals,0,signals.Length);
        }
        internal bool Current(double now){return now>=stamp&&now-stamp<=.25;}
        internal double Signal(int foot,int digit,int pad){return signals[(foot*4+digit)*3+pad];}
        // A projected midpoint is not a contact sensor. Require measured
        // pressure on both sides of the wood under one closing palm.
        internal bool LoadedPalm(int foot,double now,double poseAt,out double offset){
            offset=palmX[foot];
            return stamp==poseAt&&now>=stamp&&now-stamp<=.125+SensoryTrace.TimeTolerance&&
                SensoryTrace.Finite(offset);
        }
        internal int BearingDigits(int foot){
            int count=0;
            for(int d=0;d<4;d++)
                if(Signal(foot,d,0)+Signal(foot,d,1)+Signal(foot,d,2)>1e-8)count++;
            return count;
        }
        internal void Observe(Bird bird,BirdMotion pose){
            Observe(bird,pose,DateTime.UtcNow);
        }
        internal static double ReadPads(FootPose f,double[] target,int offset){
            bool valid;
            return SamplePads(f,target,offset,out valid);
        }
        static bool Measured(Point3D p){
            return SensoryTrace.Finite(p.X)&&SensoryTrace.Finite(p.Y)&&SensoryTrace.Finite(p.Z);
        }
        static double SamplePads(FootPose f,double[] target,int offset,out bool valid){
            var palm=f.Palm;
            // A non-finite separation can fail the overlap test just like
            // open air. Keep the provenance of the existing pad calculation.
            valid=Measured(palm)&&SensoryTrace.Finite(f.X)&&SensoryTrace.Finite(f.Grip)&&
                SensoryTrace.Finite(f.Suspension)&&SensoryTrace.Finite(f.RemoteWeight);
            double front=0,back=0,total=0;
            for(int d=0;d<4;d++){
                int k=offset+3*d;
                var first=f.Toe(d,FootPose.FirstJoint);
                var second=f.Toe(d,FootPose.SecondJoint);
                var last=f.Toe(d,FootPose.LastJoint);
                valid=valid&&Measured(first)&&Measured(second)&&Measured(last);
                double a,b,c;
                target[k]=f.PadSignal(palm,first,FootPose.DigitRadius,out a);
                target[k+1]=f.PadSignal(first,second,FootPose.MiddleRadius,out b);
                target[k+2]=f.PadSignal(second,last,FootPose.EndRadius,out c);
                total+=a+b+c;
                double load=target[k]+target[k+1]+target[k+2];
                if(d<2)front+=load;else back+=load;
            }
            // A sole can already bear weight before flexion is sufficient
            // for a prediction. Only the pressure location is used here.
            return f.RemoteWeight>=.99&&f.Load>=.01&&front>1e-8&&back>1e-8?
                total/(front+back):double.NaN;
        }
        internal void Observe(Bird bird,BirdMotion pose,DateTime utc){
            double now=bird.ObservationTime;
            if(bird.Paused||!bird.Vitals.Alive||!SensoryTrace.Finite(now)){
                Clear();return;
            }
            if(!bird.Room.HasFootMeasurement(pose,utc)){
                Continuity.Observe(bird,pose,null,now,bird.Room.RecentRailShift(now));
                ClearContacts();
                if(bird.Room.UncertainHomeLoad)Posture.Obscured(bird,pose,now);
                else Posture.Clear();
                return;
            }
            bool repeated=now==stamp;
            if(!double.IsNegativeInfinity(stamp)&&(now<stamp||now-stamp>.125+SensoryTrace.TimeTolerance))Clear();
            closure.Advance(bird,pose,Landing,stamp,now);
            stamp=now;
            Array.Clear(signals,0,signals.Length);
            bool measured=true;
            for(int i=0;i<2;i++){
                var f=pose.Feet[i];
                palmX[i]=double.NaN;
                if(!(f.Load>=0&&f.Load<=1)||(f.Load>0&&!SensoryTrace.Finite(f.Lift)))measured=false;
                if(f.Load<=0||f.Lift>0)continue;
                bool valid;
                palmX[i]=SamplePads(f,signals,i*GripMemory.Pads,out valid);
                measured=measured&&valid;
            }
            if(measured){
                Afferents.Observe(now,signals,Continuity.Forecast.Input);
                ClosureTiming.Observe(bird.Mind.Travel,pose,signals,now);
            }else{
                Afferents.Clear();ClosureTiming.Clear();
            }
            Continuity.Observe(bird,pose,measured?signals:null,now,bird.Room.RecentRailShift(now),Afferents);
            // Corrected geometry can refresh the display at the same instant.
            // It cannot supply an extra step or score its own prediction.
            if(repeated)return;
            Posture.Observe(bird,pose,signals,now);
            if(Landing.Observe(bird.Mind.Travel.Touchdowns,pose,signals,now)){
                foreach(var step in steps)step.Clear();
                scoredAt=double.NegativeInfinity;
                return;
            }
            // Unloading a resting foot is not a stride. It still produces
            // sensory feedback but cannot add a learned walking transfer.
            if(bird.Action==Act.Uyuyor||pose.RestingSupport){
                foreach(var step in steps)step.Clear();
                return;
            }
            for(int i=0;i<2;i++){
                var memory=bird.Mind.Travel.Grips[i];
                long before=memory.Transfers;
                var difference=steps[i].Observe(bird,i,pose,signals,now,utc);
                if(difference.HasValue){error=difference.Value;scoredAt=now;}
                else if(memory.Transfers!=before)scoredAt=double.NegativeInfinity;
            }
        }
    }

    // A soft contact shadow follows the measured branch surface under each load-bearing foot.
    sealed class PerchContact:AviaryGeometry
    {
        const int Along=12,Around=12;
        const double HalfWidth=.108;
        readonly MeshGeometry3D patch=new MeshGeometry3D();
        readonly PointCollection fullUV=new PointCollection();
        readonly RadialGradientBrush shade=new RadialGradientBrush();
        public readonly GeometryModel3D Model;
        double previousX=double.NaN;
        public PerchContact()
        {
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(101,38,33,30),0));
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(43,38,33,30),.53));
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(0,38,33,30),1));
            for(int j=0;j<=Along;j++)for(int i=0;i<=Around;i++){
                fullUV.Add(new Point(j/(double)Along,i/(double)Around));
                if(j==Along||i==Around)continue;
                int a=j*(Around+1)+i,b=a+1,c=a+Around+1,d=c+1;
                Triangle(patch,a,b,c);Triangle(patch,b,d,c);
            }
            fullUV.Freeze();patch.TextureCoordinates=fullUV;patch.TriangleIndices.Freeze();
            var material=new DiffuseMaterial(shade);Model=new GeometryModel3D(patch,material);
        }
        public void Update(FootPose foot,bool supported=true,double shiftX=0)
        {
            double centre=foot.X+foot.ReleaseShift.X+shiftX;
            double left=Math.Max(-PerchSurface.HalfLength,centre-HalfWidth);
            double right=Math.Min(PerchSurface.HalfLength,centre+HalfWidth);
            double density=supported&&right>left?Math.Round((1-Smooth(.015,.16,foot.Lift))*(.36+.64*foot.Grip)*(.68+.32*foot.Load),2):0;
            if(shade.Opacity!=density)shade.Opacity=density;
            bool clipped=left>centre-HalfWidth||right<centre+HalfWidth;
            if(density<=0||centre==previousX||!clipped&&patch.TextureCoordinates==fullUV&&Math.Abs(centre-previousX)<.001)return;
            var ps=new Point3DCollection((Along+1)*(Around+1));
            var uv=clipped?new PointCollection((Along+1)*(Around+1)):fullUV;
            for(int j=0;j<=Along;j++)for(int i=0;i<=Around;i++){
                double x=Mix(left,right,j/(double)Along);
                double angle=-1.60+3.46*i/Around;
                ps.Add(PerchSurface.Surface(x,angle,.0014));
                if(clipped)uv.Add(new Point((x-centre+HalfWidth)/(2*HalfWidth),i/(double)Around));
            }
            if(clipped)uv.Freeze();
            patch.TextureCoordinates=uv;patch.Positions=ps;previousX=centre;
        }
    }
}
