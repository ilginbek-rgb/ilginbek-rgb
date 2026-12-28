using System;
using System.Linq;

namespace Tunek
{
    // The overlap of the two speed inputs is evidence about an intermediate
    // speed. It need not predict the same outcome at either extreme.
    public sealed class ContactOverlap
    {
        const int Count=ContactLearning.Count;
        public double[] Ends=new double[2*Count];
        public double[] Middle=new double[Count],Support=new double[Count];
        public double[] Power=new double[Count],Error=new double[Count];

        internal double Agreement(int site){
            // 1 - E[(prediction - outcome)^2] / E[prediction^2 + outcome^2].
            // Poor agreement removes only the extra gain. Contrary evidence
            // must still be able to reverse a previously learned association.
            return Power[site]>0?Math.Max(0,1-Error[site]/Power[site]):0;
        }
        internal void Observe(int site,double predicted,double value,double step,double change){
            double residual=value-predicted;
            Power[site]+=step*(predicted*predicted+value*value-Power[site]);
            Error[site]+=step*(residual*residual-Error[site]);
            Support[site]+=step*(1-Support[site]);
            Middle[site]=Math.Max(-1,Math.Min(1,Middle[site]+change));
        }
        internal bool Valid(double[] broad,int[] episodes){
            if(Ends==null||Ends.Length!=2*Count||Middle==null||Middle.Length!=Count||
                Support==null||Support.Length!=Count||Power==null||Power.Length!=Count||
                Error==null||Error.Length!=Count)return false;
            for(int i=0;i<Ends.Length;i++)
                if(!(Ends[i]>=0&&Ends[i]<=1&&Ends[i]<=broad[i]+1e-10))return false;
            for(int i=0;i<Count;i++){
                if(!(Math.Abs(Middle[i])<=1&&Support[i]>=0&&Support[i]<=1&&
                    Power[i]>=0&&Power[i]<=2*Support[i]+1e-10&&
                    Error[i]>=0&&Error[i]<=2*Power[i]+1e-10))return false;
                if(Support[i]==0){
                    if(Middle[i]!=0||Power[i]!=0||Error[i]!=0||
                        Ends[2*i]!=broad[2*i]||Ends[2*i+1]!=broad[2*i+1])return false;
                }else if(episodes[i]==0)return false;
            }
            return true;
        }
    }

    // Each cutaneous region and the face input have two overlapping speed
    // populations. None starts out pleasant, aversive or tied to a behaviour.
    public sealed class ContactLearning
    {
        internal const int Face=7,Count=8;
        public double[] Weights=new double[2*Count],Support=new double[2*Count];
        public int[] Episodes=new int[Count];
        public ContactOverlap Overlap;
        public ContactTransfer[] Transfer;
        public ContactError[] Errors;
        public ContactHistory[] Past;
        public ContactDetail[] Detail;
        public ContactPath[] Paths;
        double EndSupport(int index){return Overlap==null?Support[index]:Overlap.Ends[index];}
        SpeedForecast Forecast(int site){
            return new SpeedForecast(Transfer==null?null:Transfer[site]);
        }
        double Population(int index,ContactLearning local,SpeedForecast general,SpeedForecast specific){
            double support=EndSupport(index);
            double prior=general.Adjust(Weights[index]*support,support);
            if(local==null)return prior;
            // Evidence belongs to the population that carried the stimulus.
            // A well-known fast contact says nothing about an untried slow one.
            double evidence=local.EndSupport(index);
            double personal=specific.Adjust(local.Weights[index]*evidence,evidence);
            return prior+evidence*(personal-prior);
        }
        internal double Expected(int site,double speed,ContactLearning local=null){
            if(site<0||site>=Count||!SensoryTrace.Finite(speed))return 0;
            speed=Life.Unit(speed);
            double broad=Read(site,speed,local,Forecast(site),local==null?new SpeedForecast():local.Forecast(site));
            double general=Refine(site,speed,broad);
            if(local==null)return general;
            // Mix alternatives, never add evidence twice if both histories
            // contain the very same encounters.
            return general+local.Exposure(site,speed)*(local.Refine(site,speed,broad)-general);
        }
        double Exposure(int site,double speed){
            double middle=2*Math.Min(speed,1-speed);
            double support=(1-speed-.5*middle)*EndSupport(2*site)+(speed-.5*middle)*EndSupport(2*site+1);
            if(Overlap!=null)support+=middle*Overlap.Support[site];
            return support;
        }
        double AdjustPath(int site,double speed,StrokeShape path,double broad){
            if(Paths==null||Paths[site]==null)return broad;
            return Paths[site].Adjust(speed,path,broad);
        }
        internal double ExpectedStroke(int site,double speed,StrokeShape path,ContactLearning local=null){
            double broad=Expected(site,speed,local);
            if(site<0||site>=Face||!SensoryTrace.Finite(speed)||path.Quality<=0)return broad;
            speed=Life.Unit(speed);
            double general=AdjustPath(site,speed,path,broad);
            if(local==null)return general;
            return general+local.Exposure(site,speed)*(local.AdjustPath(site,speed,path,broad)-general);
        }
        double Refine(int site,double speed,double broad){
            return Detail==null||Detail[site]==null?broad:Detail[site].Adjust(speed,broad);
        }
        double Read(int site,double speed,ContactLearning local,SpeedForecast general,SpeedForecast specific){
            int k=2*site;
            double low=Population(k,local,general,specific),high=Population(k+1,local,general,specific);
            double center=.5*(low+high),shared=center;
            if(Overlap!=null){
                double support=Overlap.Support[site];
                shared=general.Adjust(center+support*(Overlap.Middle[site]-center),support);
            }
            if(local!=null&&local.Overlap!=null){
                double evidence=local.Overlap.Support[site];
                double personal=specific.Adjust(center+evidence*(local.Overlap.Middle[site]-center),evidence);
                shared+=evidence*(personal-shared);
            }
            // Retain the old linear interpolation until there is evidence
            // for a different outcome in the overlap.
            double middle=2*Math.Min(speed,1-speed);
            return Math.Max(-1,Math.Min(1,(1-speed)*low+speed*high+middle*(shared-center)));
        }
        internal void Learn(int site,double speed,double value,double rate){
            LearnStroke(site,speed,value,rate,new StrokeShape());
        }
        internal void LearnStroke(int site,double speed,double value,double rate,StrokeShape path){
            if(site<0||site>=Count||!SensoryTrace.Finite(speed)||!(Math.Abs(value)<=1)||
                !SensoryTrace.Finite(rate)||rate<=0)return;
            speed=Life.Unit(speed);
            // Integrating a stroke in different numbers of frames can leave
            // roundoff at 0, .5 or 1. A tiny spurious activation would give
            // an unused band an entire first normalized sample.
            double anchor=.5*Math.Round(2*speed);
            if(Math.Abs(speed-anchor)<=1e-12)speed=anchor;
            int k=2*site;
            double middle=2*Math.Min(speed,1-speed);
            double step=Math.Min(.32,.21*rate);
            if(step==0)return;
            if(site<Face&&step*path.Quality>2e-12){
                if(Paths==null)Paths=new ContactPath[Face];
                if(Paths[site]==null)Paths[site]=new ContactPath();
                Paths[site].Observe(speed,path,value,Expected(site,speed),step);
            }
            if(step*middle==0)middle=0;
            if(Transfer==null)Transfer=new ContactTransfer[Count];
            var history=Transfer[site]??(Transfer[site]=new ContactTransfer());
            if(Detail==null)Detail=new ContactDetail[Count];
            var detail=Detail[site]??(Detail[site]=new ContactDetail());
            detail.Observe(speed,value,Read(site,speed,null,Forecast(site),new SpeedForecast()),step,history);
            // Compare with the original speed-specific forecast. A forecast
            // already blended with the alternative cannot be its control.
            history.Observe(speed,value,Read(site,speed,null,new SpeedForecast(),new SpeedForecast()),step);
            double slow=1-speed-.5*middle,fast=speed-.5*middle;
            if(middle>0){
                if(Overlap==null)Overlap=new ContactOverlap{Ends=(double[])Support.Clone()};
                if(Overlap.Support[site]==0)Overlap.Middle[site]=.5*(Weights[k]+Weights[k+1]);
            }
            // One prediction and one residual for the entire encounter. The
            // three local activations sum to one. Normalizing their squared
            // length avoids a second penalty when two units share the input.
            double predicted=slow*Weights[k]+fast*Weights[k+1]+(middle>0?middle*Overlap.Middle[site]:0);
            double agreement=middle>0?Overlap.Agreement(site):0;
            double gain=step*(1-2*speed*(1-speed)*(1-agreement));
            double residual=value-predicted;
            double change=residual/(slow*slow+middle*middle+fast*fast);
            if(Errors==null)Errors=new ContactError[Count];
            var errors=Errors[site]??(Errors[site]=new ContactError());
            if(Past==null)Past=new ContactHistory[Count];
            var prior=Past[site]??(Past[site]=new ContactHistory());
            for(int i=0;i<2;i++){
                double active=i==0?slow:fast;
                double localGain=errors.Gain(2*i,active,residual,step,gain);
                localGain=prior.Learn(2*i,active,value,residual,step,localGain);
                Weights[k+i]=Math.Max(-1,Math.Min(1,Weights[k+i]+active*change*localGain));
                // Preserve broad receptor exposure separately from evidence
                // unique to either end of the speed range.
                Support[k+i]+=step*(i==0?1-speed:speed)*(1-Support[k+i]);
                if(Overlap!=null)Overlap.Ends[k+i]+=step*active*(1-Overlap.Ends[k+i]);
            }
            if(middle>0){
                double localGain=errors.Gain(1,middle,residual,step,gain);
                localGain=prior.Learn(1,middle,value,residual,step,localGain);
                Overlap.Observe(site,predicted,value,step*middle,change*middle*localGain);
            }
            Episodes[site]=Math.Min(1000000000,Episodes[site]+1);
        }
        bool ValidTraces(){
            if(Paths!=null){
                if(Paths.Length!=Face)return false;
                for(int i=0;i<Face;i++)if(Paths[i]!=null&&!Paths[i].Valid(Episodes[i]))return false;
            }
            if(Errors==null&&Past==null&&Detail==null)return true;
            if((Errors!=null&&Errors.Length!=Count)||(Past!=null&&Past.Length!=Count)||
                (Detail!=null&&Detail.Length!=Count))return false;
            for(int i=0;i<Count;i++){
                double slow=EndSupport(2*i),fast=EndSupport(2*i+1);
                double middle=Overlap==null?0:Overlap.Support[i];
                if(Errors!=null&&Errors[i]!=null&&(Episodes[i]==0||!Errors[i].Valid(slow,middle,fast)))return false;
                if(Past!=null&&Past[i]!=null&&!Past[i].Valid(Episodes[i],slow,middle,fast))return false;
                if(Detail!=null&&Detail[i]!=null&&!Detail[i].Valid(Episodes[i],slow,middle,fast))return false;
            }
            return true;
        }
        internal bool Valid(){
            return Weights!=null&&Weights.Length==2*Count&&Weights.All(x=>Math.Abs(x)<=1)&&
                Support!=null&&Support.Length==2*Count&&Support.All(x=>x>=0&&x<=1)&&
                Episodes!=null&&Episodes.Length==Count&&Episodes.All(x=>x>=0&&x<=1000000000)&&
                (Overlap==null||Overlap.Valid(Support,Episodes))&&ValidTraces()&&
                (Transfer==null||Transfer.Length==Count&&Transfer.Select((p,i)=>p==null||p.Valid(Episodes[i])).All(ok=>ok));
        }
    }

    // Short-lived eligibility traces. Contact is observable even while the
    // microphone is masked by the bird's own voice. No simulated reward.
    internal sealed class SomaticState
    {
        // Use the same elapsed-time tolerance as the sensory sequence.
        // Equal frame stamps still carry no additional observation.
        const double FrameGap=.75+SensoryTrace.TimeTolerance,TouchWindow=1.25,FaceWindow=4;
        // Learning starts at contact. The instantaneous receptor can also
        // estimate incoming velocity before the pointer crosses the surface.
        sealed class Stroke
        {
            readonly CursorPass pass=new CursorPass();
            StrokeMotion motion;
            StrokeInterval interval;
            StrokeVelocity velocity;
            bool afterPause;
            double still;
            double fixedLength,fixedWeight,holdSpan;
            double completed,weighted,priorPixelError,passPixel;
            internal double Last,Distance,EntryError;
            System.Windows.Vector chord;
            bool closed,fragmented;
            int steps;
            internal StrokeShape Shape {
                // A straight prefix can still become a return path. Use
                // shape only after release or a measured end to the pass.
                get{return !closed||fragmented||steps<2?new StrokeShape():new StrokeShape(chord.Length,Distance,DistanceError+EntryError);}
            }
            // Each end of a straight chord can be rounded by half a pixel
            // on each axis. Repeated samples on the chord add no new error.
            internal double DistanceError {get{return priorPixelError+Math.Sqrt(2)*passPixel;}}
            double CurrentWeight(bool beforePause=false){
                double length=completed+pass.Length;
                double prior=motion.Refine(length,weighted+pass.Length*pass.Rate);
                prior=interval.Refine(prior,length,afterPause,beforePause||interval.Rest(still));
                // Partial samples at the two ends alone can spoil the
                // global fit. Require independent evidence of a change
                // in the interior before switching to local speeds.
                double? local=interval.Inconsistent?motion.StraightRate:null;
                return velocity.Refine(prior,length,still,local);
            }
            internal double Speed {
                get{return (fixedWeight+CurrentWeight())/(fixedLength+completed+pass.Length);}
            }
            internal void Finish(bool pause=false,bool interrupted=false){
                // Do not join crossings across a surface change, scale
                // change, confirmed dwell or gap in the input stream.
                closed=true;fragmented|=interrupted;
                fixedWeight+=CurrentWeight(pause);
                fixedLength+=completed+pass.Length;
                interval=new StrokeInterval();afterPause=pause;still=0;
                motion=new StrokeMotion();
                velocity=new StrokeVelocity();
                weighted=completed=holdSpan=0;
                ClosePass();
            }
            void ClosePass(){
                priorPixelError=DistanceError;passPixel=0;
                pass.Clear();
            }
            void Split(){
                completed+=pass.Length;weighted+=pass.Length*pass.Rate;
                ClosePass();
            }
            internal void Hold(TouchSense point,double now){
                still=now-Last;
                // Zero displacement alone always looks integral. A preceding
                // subpixel pass must not acquire a whole pixel of tolerance.
                if((pass.Length==0||passPixel>0)&&pass.Fits(point,now)){pass.Hold(point,now);return;}
                // A short plateau at an extremum can hide a reversal.
                // Allow one more interval of the measured plateau before
                // separating the two movements, independent of frame count.
                holdSpan=now-Last;
                Split();
            }
            internal double Add(TouchSense point,double now,double dt){
                if((holdSpan>0&&now-Last>=2*holdSpan-SensoryTrace.TimeTolerance)||
                    interval.Rest(still)||(interval.Inconsistent&&velocity.Rest(still)))Finish(true);
                else if(!pass.Fits(point,now))Split();
                still=holdSpan=0;
                // A re-entry may contribute to the speed estimate, but
                // the missing section cannot be treated as a measured turn.
                if(closed)fragmented=true;
                chord+=point.Step;steps++;
                motion.Add(point,now,dt,pass.Length==0);
                interval.Add(point,now,dt,pass.Length==0);
                velocity.Add(point,now,dt);
                Last=now;
                passPixel=Math.Max(passPixel,point.Pixel);
                double distance=pass.Add(point,now,dt);
                // The last ray confirms one point. The interval inside the
                // envelope can still contain transparent or occluded pixels.
                if(point.Entered)EntryError+=distance;
                Distance+=distance;
                return distance;
            }
        }
        // Measured positions use one rectified image grid. Two ends
        // rounded to cells can differ by one cell on each axis. A series
        // consistent with a straight pass contributes its chord, not the
        // staircase through the centres of consecutive boxes.
        struct ImageTravel
        {
            struct Axis {
                internal double Offset;
                double low,high;
                internal bool Include(double delta,double span,double cell,double dt,bool first){
                    // Once motion is resolved, do not erase it on return.
                    if(Offset*delta<0&&Math.Abs(Offset)>cell)return false;
                    Offset+=delta;
                    // Intersect velocity bounds for this interval and
                    // for the displacement since the start of the pass.
                    double lo=Math.Max((Offset-cell)/span,(delta-cell)/dt);
                    double hi=Math.Min((Offset+cell)/span,(delta+cell)/dt);
                    low=first?lo:Math.Max(low,lo);
                    high=first?hi:Math.Min(high,hi);
                    return low<=high;
                }
            }
            Axis x,y,extent;
            double span,limit,chord;
            bool Add(double dx,double dy,double ds,double dt,double amount,double cell){
                bool first=span==0;
                span+=dt;
                if(!x.Include(dx,span,cell,dt,first)||!y.Include(dy,span,cell,dt,first)||
                    !extent.Include(ds,span,cell,dt,first))return false;
                // Keep the existing per-sample saturation. Until at least
                // one component leaves the cell there is no resolved path.
                limit+=amount;
                if(Math.Abs(x.Offset)>cell||Math.Abs(y.Offset)>cell||Math.Abs(extent.Offset)>cell)
                    chord=Math.Max(chord,Math.Min(limit,.75*Math.Sqrt(
                        x.Offset*x.Offset+y.Offset*y.Offset+extent.Offset*extent.Offset)));
                return true;
            }
            internal double Advance(double dx,double dy,double ds,double dt,double amount,int width){
                // Without detector resolution there is no cell estimate.
                if(width<=0)return amount;
                double before=chord,cell=2.0/width+1e-10;
                if(Add(dx,dy,ds,dt,amount,cell))return chord-before;
                this=new ImageTravel();
                Add(dx,dy,ds,dt,amount,cell);
                return chord;
            }
        }

        sealed class Encounter
        {
            internal Person Person;
            internal int Site;
            internal double At,Last,Baseline,Slope,Motion,Mass;
            internal ImageTravel Travel;
            internal double StartTick,BodyTick,BodyLoad,CareAtStart;
            internal double? LastPointerClock;
            internal bool Tainted,Finished,CameraComplete;
            internal Stroke[] Paths;
            internal int Active=-1;
            internal double Speed {get{return Paths!=null?Paths[Site].Speed:Mass>0?Motion/Mass:0;}}
        }
        Encounter touch,face;
        Person baselinePerson;
        // Keep adaptation and recovery local to each input. A long period
        // of facial motion cannot pre-adapt an untouched receptor.
        struct InputTrace
        {
            AdaptiveTrace filter;
            double pressure;
            internal double Sample(double signal,double dt){
                // The receptor already reports the new pressure instantly.
                // Its downstream response has only experienced the preceding
                // peak and its decay, not a full frame of the new peak.
                double level=filter.Advance(dt,pressure,TouchSense.PressureDecay);
                pressure=signal;
                return level;
            }
            internal double Project(double dt){
                var copy=filter;
                return copy.Advance(dt,pressure,TouchSense.PressureDecay);
            }
        }
        // Each receptor has a separate adaptive state, integrated up to
        // the next stamp before accepting a change at that stamp.
        struct AdaptiveTrace
        {
            double adaptation,level;
            static double Change(double input,double adapted,double active){
                double diff=input*(1-.76*adapted)-active;
                return diff*(diff>0?10:1.25);
            }
            internal double Advance(double dt,double signal,double decay,double anticipation=0){
                if(dt==0)return level;
                if(signal==0&&anticipation==0){
                    if(adaptation!=0)adaptation*=Math.Exp(-dt/2.1);
                    if(level!=0)level*=Math.Exp(-dt*1.25);
                    return level;
                }
                // Continuous limit of the adaptation and activation filters.
                // A frame-wide onset boost has zero duration in that limit.
                // RK4 substeps are integration points only, never observations.
                int steps=(int)Math.Ceiling(dt/.005);
                double h=dt/steps,half=h*.5;
                double fast=Math.Exp(-half/decay);
                double slow=anticipation==0?0:Math.Exp(-half/VisualRecall.StrengthDecay);
                for(int j=0;j<steps;j++){
                    double start=Math.Max(signal,anticipation);
                    signal*=fast;anticipation*=slow;
                    double mid=Math.Max(signal,anticipation);
                    signal*=fast;anticipation*=slow;
                    double end=Math.Max(signal,anticipation);
                    double a1=(start-adaptation)/2.1,l1=Change(start,adaptation,level);
                    double a2=(mid-adaptation-half*a1)/2.1,l2=Change(mid,adaptation+half*a1,level+half*l1);
                    double a3=(mid-adaptation-half*a2)/2.1,l3=Change(mid,adaptation+half*a2,level+half*l2);
                    double a4=(end-adaptation-h*a3)/2.1,l4=Change(end,adaptation+h*a3,level+h*l3);
                    adaptation+=h*(a1+2*a2+2*a3+a4)/6;
                    level+=h*(l1+2*l2+2*l3+l4)/6;
                }
                return level;
            }
        }
        const double MotionDecay=.6;
        readonly InputTrace[] contacts=new InputTrace[(int)ContactSite.Feet];
        AdaptiveTrace faceTrace,recallTrace;
        VisualRecall recallSource;
        int recallSession;
        double previousError,previousAnticipation;
        void CaptureRecall(VisualRecall recall,double now){
            recallSource=recall;recallSession=recall.Session;
            double error=recall.Surprise(now),anticipation=recall.Anticipation(now);
            previousError=SensoryTrace.Finite(error)?Life.Unit(error):0;
            previousAnticipation=SensoryTrace.Finite(anticipation) ? .4*Life.Unit(anticipation) : 0;
        }
        double last=Double.NegativeInfinity,baseline,baselineTick,lastX,lastY,lastSize;
        SomaticDrift drift;
        double lastFrame=Double.NegativeInfinity,viewChange=Double.NegativeInfinity;
        long segment;
        double contactLevel,tone,faceMotion,faceValue,touchValue;
        bool sawFace,hadPosition;
        internal double Activation(double now){
            double dt=now-last;
            if(!(dt>=0&&dt<=SensoryTrace.MaxGap))return 0;
            // Other circuits can read between observations. Project copies
            // so neither the order nor the number of reads trains the filter.
            var motion=faceTrace;var memory=recallTrace;
            double visual=motion.Advance(dt,faceMotion,MotionDecay);
            if(recallSource!=null&&recallSource.Session==recallSession)
                visual=Math.Max(visual,memory.Advance(dt,previousError,VisualRecall.ErrorDecay,previousAnticipation));
            if(dt==0)return Math.Max(contactLevel,visual);
            double activation=visual;
            for(int i=0;i<contacts.Length;i++)activation=Math.Max(activation,contacts[i].Project(dt));
            return activation;
        }
        double ProjectTone(double dt){
            return tone+(Math.Tanh(touchValue+faceValue)-tone)*(1-Math.Exp(-dt/1.7));
        }
        internal double Tone(double now){
            double dt=now-last;
            // Hold the last available estimates between samples. Reading
            // never commits a prediction of the next pointer displacement.
            return dt>=0&&dt<=SensoryTrace.MaxGap?ProjectTone(dt):0;
        }
        internal void Clear(){
            last=Double.NegativeInfinity;touch=face=null;sawFace=hadPosition=false;baselinePerson=null;
            lastFrame=viewChange=Double.NegativeInfinity;
            contactLevel=tone=faceMotion=faceValue=touchValue=0;
            drift=new SomaticDrift();baselineTick=0;
            Array.Clear(contacts,0,contacts.Length);
            faceTrace=recallTrace=new AdaptiveTrace();
            recallSource=null;previousError=previousAnticipation=0;
        }
        // The signal used for the outcome excludes its own activation, mood
        // and motor gain. Do not credit the end of a startle as relief.
        static double Load(Bird b){return 1.4*b.Stress+.6*b.Social+.4*b.Fatigue;}
        Encounter Begin(Bird b,int site,double now){
            return new Encounter{At=now,Last=now,Site=site,Person=b.VisiblePerson,
                Baseline=Load(b),StartTick=b.Time,Slope=drift.Estimate,CareAtStart=b.LastBond};
        }
        static ContactLearning Local(Bird b,Encounter e){
            return e!=null&&e.Person!=null&&e.Person==b.VisiblePerson?e.Person.Contact:null;
        }
        double FaceValue(Bird b,FaceObservation view){
            if(face==null||!hadPosition||!b.PersonSeen||view.Count!=1||
                view.Segment!=segment||face.Person!=b.VisiblePerson)return 0;
            return .55*b.Mind.Senses.Contact.Expected(face.Site,face.Speed,Local(b,face));
        }
        static void End(Bird b,Encounter e,double tick,double load,Person present){
            if(e.Finished)return;
            e.Finished=true;
            if(e.Tainted||e.Mass<=0||e.Person!=present||
                e.Person!=null&&!b.People.Contains(e.Person))return;
            if(e.Paths!=null){
                var leading=e.Paths[e.Site];
                double lower=leading.Distance-leading.DistanceError-leading.EntryError;
                foreach(var other in e.Paths){
                    if(other!=null&&other!=leading&&other.Distance>0&&
                        other.Distance+other.DistanceError+1e-10>=lower)return;
                }
            }
            // Sensor time delimits the event, but only completed life steps
            // can contribute its predicted background load.
            double outcome=Math.Tanh(36*(e.Baseline+e.Slope*(tick-e.StartTick)-load));
            double rate=b.Traits.LearningRate;
            var shape=e.Paths==null?new StrokeShape():e.Paths[e.Site].Shape;
            b.Mind.Senses.Contact.LearnStroke(e.Site,e.Speed,outcome,rate,shape);
            if(e.Person!=null)e.Person.Contact.LearnStroke(e.Site,e.Speed,outcome,rate,shape);
        }
        // A later sample can confirm that a stroke ended, but cannot supply
        // its outcome. A changed camera track must also be later on the
        // acquisition clock. A skipped transition has no reliable onset.
        bool SeparateView(Bird b,FaceObservation view,bool synchronous,double? pointerClock){
            if(view.Segment==segment&&sawFace==b.PersonSeen&&baselinePerson==b.VisiblePerson)return true;
            if(synchronous)return true;
            if(view.At<=lastFrame||!(view.Segment==segment||view.Segment==segment+1))return false;
            return touch.LastPointerClock.HasValue&&pointerClock.HasValue&&view.At<=pointerClock.Value&&
                view.At-touch.LastPointerClock.Value>TouchWindow+SensoryTrace.TimeTolerance;
        }
        static bool HasPosition(Bird b,FaceObservation view){
            return b.PersonSeen&&view.Count==1&&SensoryTrace.Finite(b.FaceX)&&
                SensoryTrace.Finite(b.FaceY)&&SensoryTrace.Finite(b.FaceArea)&&b.FaceArea>=0&&
                SensoryTrace.Finite(view.HeightToWidth)&&view.HeightToWidth>0;
        }
        void ObserveFace(Bird b,double now,FaceObservation view,bool moving){
            if(view.At==lastFrame)return;
            double elapsed=view.At-lastFrame;
            // Presence and identity can remain observable even when the
            // bounding box is unusable. Only interrupt the motion trace.
            bool single=HasPosition(b,view);
            bool different=b.PersonSeen&&view.Count==1&&face!=null&&face.Person!=b.VisiblePerson;
            bool changed=sawFace!=b.PersonSeen||view.Segment!=segment||different;
            if(changed){
                viewChange=now;
                if(touch!=null)touch.Tainted=true;
            }
            // An ambiguous interval cannot supply motion or complete a prior
            // trial. A brief occlusion of a completed one must not renew it.
            if(face!=null&&(!single||changed)&&(!face.Finished||different||now-face.Last>FrameGap))face=null;
            double size=single?Math.Sqrt(b.FaceArea):0;
            if(single){
                if(face==null){
                    face=Begin(b,ContactLearning.Face,now);
                    face.Tainted=moving||touch!=null;
                }else if(hadPosition&&!changed){
                    // Keep the old spatial scale at 4 camera samples/s. A
                    // newly visible face has no velocity until a second view.
                    // Measure displacement on a common image-width scale.
                    // Translation and symmetric expansion are independent components.
                    double dx=b.FaceX-lastX,dy=(b.FaceY-lastY)*view.HeightToWidth;
                    double ds=2*(size-lastSize)*Math.Sqrt(view.HeightToWidth);
                    double shift=Math.Sqrt(dx*dx+dy*dy+ds*ds);
                    double speed=Life.Unit(.75*shift/elapsed);
                    faceMotion=Math.Max(faceMotion,speed);
                    if(!face.Finished&&!face.CameraComplete){
                        // A frame beyond the window proves continuity, but
                        // a displacement spanning the edge cannot be dated.
                        // Keep the live motion signal above and average only
                        // intervals wholly inside the camera window.
                        double span=face.Mass+elapsed;
                        if(span<=FaceWindow+SensoryTrace.TimeTolerance){
                            face.Motion+=face.Travel.Advance(dx,dy,ds,elapsed,elapsed*speed,view.GridWidth);
                            face.Mass=span;
                        }
                        face.CameraComplete=span>=FaceWindow-SensoryTrace.TimeTolerance;
                        if(face.CameraComplete)face.Travel=new ImageTravel();
                    }
                }
                face.Last=now;
            }
            // Presence is observable even when no individual can be tracked.
            if(b.PersonSeen&&!sawFace)faceMotion=1;
            segment=view.Segment;lastFrame=view.At;hadPosition=single;sawFace=b.PersonSeen;
            lastX=single?b.FaceX:0;lastY=single?b.FaceY:0;lastSize=size;
        }
        void ObserveFaceOutcome(Bird b,double now,FaceObservation view,bool moving){
            if(face==null||face.Finished)return;
            // A repeated camera stamp can accompany a new body measurement.
            // It cannot extend camera coverage or hide a contradictory track.
            if(!b.PersonSeen||view.Count!=1||view.Segment!=segment||face.Person!=b.VisiblePerson){
                face=null;return;
            }
            double age=now-face.At;
            if(age<=FaceWindow+SensoryTrace.TimeTolerance){
                // Care can independently change both stress and social load.
                // Only compare the marker inside the eligible body window.
                if(moving||b.LastBond!=face.CareAtStart)face.Tainted=true;
                face.BodyTick=b.Time;face.BodyLoad=Load(b);
            }
            // The clocks have separate origins. Require coverage on both.
            // A late confirmation may not replace the last eligible outcome.
            if(face.CameraComplete&&age>=FaceWindow-SensoryTrace.TimeTolerance)
                End(b,face,face.BodyTick,face.BodyLoad,b.VisiblePerson);
        }
        internal void Sample(Bird b,double now,bool continuous,bool pointer=true,FaceObservation? observation=null,
            double? pointerClock=null){
            if(!continuous||b.Paused||b.Action==Act.Uyuyor||!b.Vitals.Alive||!SensoryTrace.Finite(now)){Clear();return;}
            if(now==last)return;
            if(!SensoryTrace.Finite(Load(b))){Clear();return;}
            var view=observation??new FaceObservation(now,b.PersonSeen?1:0);
            double frame=view.At;
            if(Double.IsInfinity(frame)||Double.IsNaN(frame)){Clear();return;}
            double dt=now-last;
            if(dt<=0||dt>SensoryTrace.MaxGap||frame<lastFrame||frame-lastFrame>FrameGap){
                Clear();last=now;lastFrame=frame;baseline=Load(b);baselineTick=b.Time;baselinePerson=b.VisiblePerson;
                CaptureRecall(b.Attention.Recall,now);
                segment=view.Segment;sawFace=b.PersonSeen;hadPosition=HasPosition(b,view);
                if(hadPosition){
                    face=Begin(b,ContactLearning.Face,now);
                    faceValue=FaceValue(b,view);
                    lastX=b.FaceX;lastY=b.FaceY;lastSize=Math.Sqrt(b.FaceArea);
                }
                return;
            }
            bool quiet=touch==null&&(face==null||face.Finished);
            var point=b.Attention.Touch;
            int site=(int)point.Site-1;
            if(!pointer)touch=null;
            bool moving=pointer&&site>=0&&point.Travel>0&&point.At==now;
            if(touch!=null&&now-touch.Last>TouchWindow+SensoryTrace.TimeTolerance){
                if(SeparateView(b,view,!observation.HasValue,pointerClock)){
                    End(b,touch,baselineTick,baseline,baselinePerson);
                    touch=null;
                }else touch.Tainted=true;
            }
            last=now;
            faceTrace.Advance(dt,faceMotion,MotionDecay);
            faceMotion*=Math.Exp(-dt/MotionDecay);
            ObserveFace(b,now,view,moving);
            ObserveFaceOutcome(b,now,view,moving);
            if(touch!=null){
                // A late sample can already have closed the previous stroke
                // above. Never attribute subsequent care to that stroke.
                if(touch.Person!=b.VisiblePerson||b.LastBond!=touch.CareAtStart)touch.Tainted=true;
                if(touch.Active>=0){
                    var path=touch.Paths[touch.Active];
                    bool split=point.At==now&&(point.ScaleChanged||point.Entered&&site==touch.Active);
                    if(site!=touch.Active||now-touch.Last>SensoryTrace.MaxGap||split){
                        path.Finish(false,split);touch.Active=-1;
                    }else if(!moving&&point.At==now)path.Hold(point,now);
                }
                if(now-touch.Last>=TouchWindow-SensoryTrace.TimeTolerance){
                    End(b,touch,b.Time,Load(b),b.VisiblePerson);touch=null;
                }
            }
            if(moving){
                if(touch==null){
                    touch=Begin(b,site,now);
                    touch.Paths=new Stroke[contacts.Length];
                    // A face can arrive or leave without an identity match.
                    // Do not assign a shared change in load to that stroke.
                    touch.Tainted=now-viewChange<=.1+1e-8;
                }
                // A continuous pass across adjacent patches is one event.
                // Assign it to the region with the most accumulated travel.
                touch.Last=now;touch.LastPointerClock=pointerClock;
                touch.Active=site;
                var path=touch.Paths[site]??(touch.Paths[site]=new Stroke());
                // Shorten distance and duration together at surface entry.
                touch.Mass+=path.Add(point,now,dt*point.ContactSpan);
                if(path.Distance>touch.Paths[touch.Site].Distance)touch.Site=site;
            }
            var recall=b.Attention.Recall;
            if(recallSource!=recall||recallSession!=recall.Session){
                recallTrace=new AdaptiveTrace();
                previousError=previousAnticipation=0;
            }
            recallTrace.Advance(dt,previousError,VisualRecall.ErrorDecay,previousAnticipation);
            CaptureRecall(recall,now);
            // A declining peak in one patch may hide the onset in another.
            // Filter every patch (including release) before comparing them.
            contactLevel=0;
            double positive=0,negative=0;
            var local=Local(b,touch);
            for(int i=0;i<contacts.Length;i++){
                double input=pointer?point.Pressure((ContactSite)(i+1),now):0;
                contactLevel=Math.Max(contactLevel,contacts[i].Sample(input,dt));
                if(input==0||touch==null)continue;
                var path=touch.Paths[i];
                if(path==null||now-path.Last>=TouchWindow-SensoryTrace.TimeTolerance)continue;
                // Apply a learned expectation only to its own pressure and
                // speed. Adjacent regions cannot multiply same-sign evidence.
                double projected=input*b.Mind.Senses.Contact.ExpectedStroke(i,path.Speed,path.Shape,local);
                positive=Math.Max(positive,projected);
                negative=Math.Min(negative,projected);
            }
            // Pointer travel describes the interval that just ended. A
            // newly seen face, speed or learned outcome is only known now.
            touchValue=positive+negative;
            tone=ProjectTone(dt);
            faceValue=FaceValue(b,view);
            double load=Load(b);
            // Both ends must be outside an evaluation. Do not feed an
            // outcome back as background for a second encounter.
            if(quiet&&touch==null&&(face==null||face.Finished))
                drift.Observe(b.Time-baselineTick,load-baseline);
            else drift=new SomaticDrift();
            baseline=load;baselineTick=b.Time;baselinePerson=b.VisiblePerson;
        }
    }
}
