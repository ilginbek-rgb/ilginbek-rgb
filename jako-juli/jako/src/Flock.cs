using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Tunek
{
    internal struct PlumageChange
    {
        internal double? Colour,Head,Body;
    }

    internal sealed class ParrotSight
    {
        public Rectangle Bounds;
        public double[] Colors;
        public byte[] Pose;
        public DateTime CapturedUtc;
        internal bool MeshSample;
        internal RetinalMotion Surface;
        internal bool Fragment{get{return Surface!=null&&!Surface.Broad;}}
        // A coarse, contrast-normalized layout inside the detected body. It is transient.
        internal static byte[] Posture(Bitmap image,Rectangle box){
            const int cols=6,rows=9;
            var light=new double[cols*rows];
            for(int y=0;y<rows;y++)for(int x=0;x<cols;x++){
                int px=box.Left+(int)(box.Width*(.16+.68*(x+.5)/cols));
                int py=box.Top+(int)(box.Height*(.05+.85*(y+.5)/rows));
                var c=image.GetPixel(px,py);light[y*cols+x]=.299*c.R+.587*c.G+.114*c.B;
            }
            double mean=light.Average(),scale=Math.Max(20,Math.Sqrt(light.Average(n=>(n-mean)*(n-mean))));
            return light.Select(n=>(byte)Math.Round(Math.Min(255,Math.Max(0,128+48*(n-mean)/scale)))).ToArray();
        }
        internal static double PostureChange(byte[] old,byte[] next,int first,int end){
            if(old==null||next==null)return 0;
            double change=0;for(int i=first;i<end;i++)change+=Math.Abs(old[i]-next[i]);
            return change/((end-first)*90);
        }
        public PointF Centre {get{return new PointF(Bounds.Left+Bounds.Width*.5f,Bounds.Top+Bounds.Height*.5f);}}
        internal static int PigmentBin(Color c){
            int hi=Math.Max(c.R,Math.Max(c.G,c.B)),lo=Math.Min(c.R,Math.Min(c.G,c.B));
            return hi-lo<29?Math.Min(3,(c.R+c.G+c.B)/192):4+Math.Min(5,(int)(c.GetHue()/60));
        }
        public static double[] Pigment(Bitmap source,Rectangle bounds)
        {
            // Central plumage samples only. Luminance bins distinguish greys; chroma bins distinguish coloured plumage.
            var result=new double[10];double total=0;
            for(int y=1;y<=9;y++)for(int x=1;x<=9;x++){
                double dx=(x-5)/5.0,dy=(y-5)/5.0;if(dx*dx+dy*dy>1)continue;
                int px=bounds.Left+(int)(bounds.Width*(.18+.064*x)),py=bounds.Top+(int)(bounds.Height*(.12+.071*y));
                var c=source.GetPixel(px,py);
                int bin=PigmentBin(c);
                double w=1.3-.45*(dx*dx+dy*dy);result[bin]+=w;total+=w;
            }
            if(total>0)for(int i=0;i<result.Length;i++)result[i]/=total;
            return result;
        }
        public static bool GreyPlumage(Bitmap image,Rectangle box)
        {
            // Cross-check a confident bird proposal against the Congo grey's plumage and dark bill.
            // This path is useful for rendered birds whose simplified lighting confuses the photo classifier.
            if(box.Height<32||box.Width<18||box.Width>1.8*box.Height)return false;
            int grey=0,pale=0,bill=0,tail=0,upperRed=0;double tailX=0,bodyX=0;
            const int cols=38,rows=44;
            for(int y=0;y<rows;y++)for(int x=0;x<cols;x++){
                var c=image.GetPixel(box.Left+(int)((x+.5)*box.Width/cols),box.Top+(int)((y+.5)*box.Height/rows));
                int light=(c.R+c.G+c.B)/3;
                int chroma=Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B));
                if(y>7&&y<34&&x>5&&x<33&&light>39&&light<184&&chroma<32){grey++;bodyX+=x;}
                if(y<16&&light>=93&&chroma<32)pale++;
                if(y<16&&light<43&&chroma<28)bill++;
                if(c.R>=56&&c.R>c.G*1.6+7&&c.R>c.B*1.48+6){
                    if(y>rows*.57){tail++;tailX+=x;}else upperRed++;
                }
            }
            return grey>=160&&pale>=22&&bill>=6&&tail>=5&&tail<220&&upperRed<=tail*.30
                &&Math.Abs(tailX/tail-bodyX/grey)>cols*.08;
        }
        public static double Difference(double[] a,double[] b)
        {
            if(a==null||b==null)return 0;
            double sum=0;for(int i=0;i<a.Length;i++)sum+=Math.Abs(a[i]-b[i]);return sum*.5;
        }
        internal static PlumageChange Change(ParrotSight first,ParrotSight last,bool[] excluded=null){
            if(first.Surface!=null&&last.Surface!=null&&first.MeshSample==last.MeshSample)
                return first.Surface.Compare(last.Surface,excluded);
            if(first.Surface!=null||last.Surface!=null)return new PlumageChange();
            var change=new PlumageChange();
            if(first.Colors!=null&&last.Colors!=null)change.Colour=Difference(first.Colors,last.Colors);
            if(first.Pose!=null&&last.Pose!=null){
                change.Head=PostureChange(first.Pose,last.Pose,0,18);
                change.Body=PostureChange(first.Pose,last.Pose,18,54);
            }
            return change;
        }
        internal static double MotionBetween(ParrotSight first,ParrotSight last,bool[] excluded=null){
            var a=first.Centre;var b=last.Centre;
            var change=Change(first,last,excluded);
            double size=Math.Max(first.Bounds.Width,first.Bounds.Height);
            return Life.Unit(Math.Sqrt(Math.Pow(b.X-a.X,2)+Math.Pow(b.Y-a.Y,2))/(size*.52)
                +1.4*change.Colour.GetValueOrDefault()+.75*Math.Abs(Math.Log((double)last.Bounds.Height/first.Bounds.Height))
                +.5*change.Head.GetValueOrDefault()+.35*change.Body.GetValueOrDefault());
        }
    }

    internal sealed class PeerTrack
    {
        public int Id,Hits,Misses;
        public double VX,VY,Motion;
        public readonly double[] Movement=new double[6];
        public int Samples;
        public double LastSample;
        public ParrotSight Sight;
        DateTime lastSourceFrame;
        double lastUnstamped=double.NegativeInfinity;
        internal double? SampleAt {get;private set;}
        internal void ReadSampleTime(DateTime frame,double now,double deliveryAge){
            var source=Sight.CapturedUtc;
            SampleAt=null;
            if(source!=DateTime.MinValue){
                if(source<=lastSourceFrame||frame!=DateTime.MinValue&&source>frame)return;
                if(frame!=DateTime.MinValue){
                    double lag=(frame-source).TotalSeconds;
                    if(lag>now||deliveryAge+lag>PeerAttention.VisualLifetime)return;
                    now-=lag;
                }
                lastSourceFrame=source;
            }else{
                // Legacy inputs use the life clock as their only timestamp.
                if(frame!=DateTime.MinValue||now<=lastUnstamped)return;
                lastUnstamped=now;
            }
            SampleAt=now;
        }
        PlumageMemory passivePeer;
        DateTime passiveStamp;
        double passiveAt;
        bool passiveMesh;
        internal double LastTrialAt {get;private set;}
        internal void DuringTrial(double at){passivePeer=null;LastTrialAt=at;}
        internal double PassiveSeconds(PlumageMemory peer,bool continuous){
            var source=Sight.CapturedUtc;
            if(!continuous||passivePeer!=peer||passiveMesh!=Sight.MeshSample||
                (passiveStamp==DateTime.MinValue)!=(source==DateTime.MinValue))passivePeer=null;
            if(!SampleAt.HasValue||peer==null)return 0;
            double elapsed=0;
            if(passivePeer!=null){
                elapsed=source==DateTime.MinValue?SampleAt.Value-passiveAt:(source-passiveStamp).TotalSeconds;
                if(elapsed<=0)return 0;
            }
            passivePeer=peer;passiveAt=SampleAt.Value;passiveStamp=source;passiveMesh=Sight.MeshSample;
            return elapsed<=8?elapsed:0;
        }
        internal double[] StablePigment {get;private set;}
        internal int PigmentSamples {get;private set;}
        internal bool ConsistentColour {get{return !Sight.Fragment&&StablePigment!=null&&PigmentSamples>=3&&
            ParrotSight.Difference(StablePigment,Sight.Colors)<=.22;}}
        byte[] broadPatch;
        DateTime broadAt;
        bool discardPigmentSeed;
        internal PlumageMemory ConfirmedPeer{get;private set;}
        internal void Confirm(PlumageMemory peer){
            // Only a whole, independently sampled observation can start or
            // refresh continuity. A partial match never extends the clock.
            if(Sight.Surface==null)return;
            if(Sight.Fragment){
                if(peer!=ConfirmedPeer){ResetPigment();discardPigmentSeed=true;}
                return;
            }
            if(peer==null||!ConsistentColour){ClearConfirmation();return;}
            if(Sight!=measurement)return;
            broadPatch=Sight.Surface.Pigments;broadAt=Sight.CapturedUtc;ConfirmedPeer=peer;
        }
        void ClearConfirmation(){broadPatch=null;broadAt=DateTime.MinValue;ConfirmedPeer=null;}
        void ResetPigment(){ClearConfirmation();StablePigment=null;PigmentSamples=0;}
        void ObservePigment(ParrotSight old,ParrotSight next){
            if(next.Fragment||next.Colors==null)return;
            if(!discardPigmentSeed&&!old.Fragment&&old.Colors!=null&&
                (StablePigment==null||ParrotSight.Difference(StablePigment,old.Colors)>.30)){
                StablePigment=(double[])old.Colors.Clone();PigmentSamples=1;
            }
            if(StablePigment==null||ParrotSight.Difference(StablePigment,next.Colors)>.30){
                StablePigment=(double[])next.Colors.Clone();PigmentSamples=1;return;
            }
            PigmentSamples=Math.Min(8,PigmentSamples+1);
            for(int i=0;i<StablePigment.Length;i++)StablePigment[i]+=(next.Colors[i]-StablePigment[i])/PigmentSamples;
        }
        ParrotSight measurement;
        readonly bool[] interrupted=new bool[RetinalMotion.Cells];
        // Colour, head and body need their own denominators. A view of
        // the feet cannot add a sample of a motionless head.
        readonly int[] regional=new int[3];
        internal const int Colour=1,Head=2,Body=4,AllRegions=Colour|Head|Body;
        int available=AllRegions;
        // The asynchronous reader can receive a new frame between posture
        // measurements. Date the estimate by its own source frame.
        internal DateTime PoseStamp {
            get{
                if(Sight.Surface==null||measurement==null)return Sight.CapturedUtc;
                return measurement.Fragment?DateTime.MinValue:measurement.CapturedUtc;
            }
        }
        internal static int Supported(int[] counts){
            if(counts==null)return AllRegions;
            return (counts[0]>=3?Colour:0)|(counts[1]>=3?Head:0)|(counts[2]>=3?Body:0);
        }
        internal int MotionMask {get{return measurement==null?AllRegions:available&Supported(regional);}}
        void InterruptRegions(ParrotSight old,ParrotSight next){
            if(next.Surface!=null)next.Surface.ExcludeMissing(interrupted);
            if(old.Surface==null&&next.Surface==null){
                if(old.Pose==null||next.Pose==null)available&=Colour;
                if(old.Colors==null||next.Colors==null)available&=Head|Body;
                return;
            }
            if(old.Surface==null||next.Surface==null){available=0;return;}
            // Withdraw support as soon as the last common cell disappears,
            // including frames between two posture measurements.
            int shared=0;
            for(int i=0;i<interrupted.Length&&shared!=AllRegions;i++)
                if(!interrupted[i]&&old.Surface.Pigments[i]!=0)
                    shared|=Colour|(i<RetinalMotion.Cells/3?Head:Body);
            available&=shared;
        }
        // A held source can be seen through a different opening on a
        // later render. It may withdraw evidence but cannot supply a new
        // pose. The short comparison starts at Sight, the slower one at
        // measurement. These intervals need separate visibility masks.
        bool[] hiddenSinceSight;
        internal void RetainView(ParrotSight view){
            if(view.Surface==null||Sight.Surface==null)return;
            if(hiddenSinceSight==null)hiddenSinceSight=new bool[RetinalMotion.Cells];
            view.Surface.ExcludeMissing(hiddenSinceSight);
            InterruptRegions(measurement??Sight,view);
        }
        internal double StepMotion(ParrotSight next){
            // There is no visual interval across a lost retinal track.
            bool gap=Misses!=0&&(Sight.Surface!=null||next.Surface!=null);
            double value=gap?0:ParrotSight.MotionBetween(Sight,next,hiddenSinceSight);
            if(hiddenSinceSight!=null)Array.Clear(hiddenSinceSight,0,hiddenSinceSight.Length);
            return value;
        }
        double measurementAt;
        const double SamplePeriod=.20,MotionThreshold=.05;
        // A standalone detector sample is instantaneous. A tracker pair
        // with no continuous source has no usable duration.
        double? stepDuration=0,slowDuration;
        bool crossed;
        internal double? MovementFrom {
            get {
                double? span=Motion>MotionThreshold?stepDuration:slowDuration;
                return SampleAt-span;
            }
        }
        internal bool MotionSince(double since){
            // Both ends must belong to the same uninterrupted observation.
            var start=MovementFrom;
            return start.HasValue&&VisualClock.By(since,start.Value);
        }
        public void Sample(ParrotSight next,double now){
            var old=measurement??Sight;
            double dt=now-(measurement==null?LastSample:measurementAt);
            // Divide ticks directly. On this runtime TotalSeconds can round
            // exactly 200 ms below the sampling boundary.
            if(old.CapturedUtc!=DateTime.MinValue&&next.CapturedUtc!=DateTime.MinValue)
                dt=(next.CapturedUtc-old.CapturedUtc).Ticks/(double)TimeSpan.TicksPerSecond;
            slowDuration=null;
            if(Misses!=0||dt>15||next.MeshSample!=Sight.MeshSample){
                stepDuration=null;crossed=false;
                measurement=next;measurementAt=now;Samples=0;Array.Clear(Movement,0,Movement.Length);
                Array.Clear(regional,0,regional.Length);available=0;
                Array.Clear(interrupted,0,interrupted.Length);
                ResetPigment();discardPigmentSeed=false;return;
            }
            stepDuration=next.CapturedUtc==DateTime.MinValue?now-LastSample:
                (next.CapturedUtc-Sight.CapturedUtc).Ticks/(double)TimeSpan.TicksPerSecond;
            if((next.CapturedUtc==DateTime.MinValue)!=(old.CapturedUtc==DateTime.MinValue)||
                (next.CapturedUtc==DateTime.MinValue)!=(Sight.CapturedUtc==DateTime.MinValue)||stepDuration<=0)
                stepDuration=null;
            // Even a brief contradictory view between sampling instants
            // breaks the link. No unseen colour is added to the estimate.
            if(next.Fragment){
                if(!(stepDuration>0&&CareReading.Recent(next.CapturedUtc,broadAt,EyeFlock.ContinuitySeconds)&&
                    RetinalMotion.SharedDifference(broadPatch,next.Surface.Pigments)<=.22)){
                    ResetPigment();
                    // A later broad view must not reuse a pre-break sample
                    // as its first vote, even if the break lasted under 200 ms.
                    discardPigmentSeed=true;
                }
            }else if(broadPatch!=null&&(!stepDuration.HasValue||next.Surface==null||
                ParrotSight.Difference(StablePigment,next.Colors)>.22))ClearConfirmation();
            // Keep the instantaneous signal for display and attention. For
            // sound pairing a gradual change may span several fresh poses.
            // Compare endpoints, never sum jitter or re-credit a held pose.
            if(!crossed&&stepDuration>0&&stepDuration<SamplePeriod&&Motion>0){
                if(Motion>MotionThreshold)crossed=true;
                else if(old!=Sight&&dt>stepDuration&&ParrotSight.MotionBetween(old,next,interrupted)>MotionThreshold){
                    slowDuration=dt;crossed=true;
                }
            }
            // An intervening cover can break continuity in just part of the
            // pose. Never join those endpoints into a gradual movement.
            if(dt<SamplePeriod){
                if(measurement==null){measurement=old;measurementAt=LastSample;}
                InterruptRegions(old,next);
                return;
            }
            crossed=false;
            measurement=next;measurementAt=now;
            ObservePigment(old,next);
            discardPigmentSeed=false;
            var a=old.Centre;var b=next.Centre;
            double size=Math.Max(1,Math.Max(old.Bounds.Width,old.Bounds.Height));
            var appearance=ParrotSight.Change(old,next,interrupted);
            Array.Clear(interrupted,0,interrupted.Length);
            double?[] changes={Math.Abs(b.X-a.X)/size,Math.Abs(b.Y-a.Y)/size,
                Math.Abs(Math.Log((double)next.Bounds.Height/old.Bounds.Height)),appearance.Colour,appearance.Head,appearance.Body};
            Samples=Math.Min(10000,Samples+1);
            available=0;
            for(int i=0;i<changes.Length;i++){
                if(!changes[i].HasValue)continue;
                int count=Samples;
                if(i>=3){
                    available|=1<<(i-3);
                    count=regional[i-3]=Math.Min(8,regional[i-3]+1);
                }
                double speed=Math.Max(0,changes[i].Value-.025)/dt;
                Movement[i]+=(1-Math.Exp(-8*speed)-Movement[i])/Math.Min(8,count);
            }
        }
    }
    internal sealed class FlockTracker
    {
        readonly List<PeerTrack> tracks=new List<PeerTrack>();
        int nextId;
        public PeerTrack[] Visible {get{return tracks.Where(t=>t.Hits>=2&&t.Misses==0).ToArray();}}
        static double Cost(PeerTrack track,ParrotSight next){
            var old=track.Sight;var p=old.Centre;var q=next.Centre;
            double size=Math.Max(45,Math.Max(old.Bounds.Width,old.Bounds.Height));
            double distance=Math.Sqrt(Math.Pow(p.X+track.VX-q.X,2)+Math.Pow(p.Y+track.VY-q.Y,2))/size;
            double color=ParrotSight.Difference(old.Colors,next.Colors);
            if((old.Fragment||next.Fragment)&&old.Surface!=null&&next.Surface!=null&&old.MeshSample==next.MeshSample)
                color=RetinalMotion.SharedDifference(old.Surface.Pigments,next.Surface.Pigments)??color;
            if(distance>1.7+.35*track.Misses||color>.79)return double.PositiveInfinity;
            return distance+.95*color+.27*Math.Abs(Math.Log((double)next.Bounds.Height/old.Bounds.Height));
        }
        static bool SameCapture(PeerTrack track,ParrotSight item){
            return track.Misses==0&&track.Sight.CapturedUtc==item.CapturedUtc&&
                track.Sight.MeshSample==item.MeshSample&&(item.MeshSample||track.Sight.Bounds==item.Bounds);
        }
        // When every source is held there are no new tracks or sample
        // times. A sight lost while a second one remains must still break
        // continuity. More renders cannot turn that loss into more misses.
        internal void Retain(IList<ParrotSight> items){
            foreach(var track in tracks){
                if(track.Misses!=0)continue;
                var item=items.FirstOrDefault(s=>SameCapture(track,s));
                if(item==null)track.Misses=1;
                else track.RetainView(item);
            }
        }
        public void Update(IList<ParrotSight> items,double now,Predicate<ParrotSight> repeat=null,
            double? captureLimit=null)
        {
            var used=new HashSet<int>();var matched=new HashSet<PeerTrack>();
            // Retain the last measurement of any unchanged input, but do not
            // resample its posture, count a hit or let it claim a different track.
            if(repeat!=null)for(int i=0;i<items.Count;i++){
                var item=items[i];if(!repeat(item))continue;
                used.Add(i);
                var retained=tracks.FirstOrDefault(t=>!matched.Contains(t)&&SameCapture(t,item));
                if(retained!=null){retained.RetainView(item);matched.Add(retained);}
            }
            // A fresh view elsewhere can keep the scene current while
            // this track still holds an old pose. Check the two acquisition
            // times before joining them or computing any displacement.
            var pairs=(from t in tracks where !matched.Contains(t) from i in Enumerable.Range(0,items.Count)
                       where !used.Contains(i)&&(!captureLimit.HasValue||
                           CareReading.Recent(items[i].CapturedUtc,t.Sight.CapturedUtc,captureLimit.Value))
                       let c=Cost(t,items[i]) where !Double.IsInfinity(c) orderby c select new {Track=t,Index=i,Cost=c}).ToArray();
            foreach(var pair in pairs){
                var t=pair.Track;if(matched.Contains(t)||used.Contains(pair.Index))continue;
                matched.Add(t);used.Add(pair.Index);var item=items[pair.Index];var a=t.Sight.Centre;var b=item.Centre;
                t.VX=.5*t.VX+.5*(b.X-a.X);t.VY=.5*t.VY+.5*(b.Y-a.Y);
                t.Motion=t.StepMotion(item);
                t.Sample(item,now);t.LastSample=now;
                bool reacquired=t.Hits>=2&&t.Misses==1&&pair.Cost<.50;
                t.Hits=t.Misses==0||reacquired?Math.Min(10000,t.Hits+1):1;t.Misses=0;t.Sight=item;
            }
            foreach(var t in tracks)if(!matched.Contains(t))t.Misses++;
            tracks.RemoveAll(t=>t.Misses>=2);
            for(int i=0;i<items.Count;i++)if(!used.Contains(i))
                tracks.Add(new PeerTrack{Id=++nextId,Hits=1,Sight=items[i],LastSample=now});
        }
        public void Clear(){tracks.Clear();}
    }

    internal sealed class PeerListening
    {
        public int Generation;
        public double Start,At;
        public byte[] Sound;
        internal PlumageMemory AwaitingMotion;
        public bool Shared;
        internal WordClock? DeviceTime;
        internal bool SameSamples(PeerListening other){
            // Measure relative sample offsets. Rounding two absolute clocks
            // separately can split one replay or merge neighbouring samples.
            return Math.Abs(Start-other.Start)*Acoustics.Rate<.5&&Math.Abs(At-other.At)*Acoustics.Rate<.5;
        }
    }
    internal sealed class PeerAttention
    {
        internal const double VisualLifetime=8;
        readonly Dictionary<int,PlumageMemory> seen=new Dictionary<int,PlumageMemory>();
        readonly Dictionary<int,double> visits=new Dictionary<int,double>();
        int focus=-1,trial=-1;double chooseAt,called,baseline;
        const int Uncertain=-2,Empty=-1;
        int solo=Uncertain,generation;
        double since,observed=-1000,heardAt=-1000,heardStart;
        const double MotionBefore=5,MotionAfter=4;
        // A later competing source closes the interval without erasing
        // earlier evidence. A peer identity change discards every interval.
        sealed class SoloRun {internal double From,Until=double.PositiveInfinity;}
        struct Movement {internal double From,At,DeviceAt;internal SoloRun Run;}
        readonly Queue<Movement> motionTimes=new Queue<Movement>();
        SoloRun motionRun;
        PlumageMemory motionPeer;
        // A detector can keep its numerical track across a change in visual
        // identity. Date the uninterrupted evidence, not the decoder callback.
        double motionSince;
        bool sharedView;
        // Only anonymous intervals of possible presence, never images or
        // identities. A later arrival must not overwrite an earlier sighting.
        sealed class Presence {internal double From,Through;}
        readonly Queue<Presence> presence=new Queue<Presence>();
        Presence current;
        byte[] heardVoice;
        // A completed interval keeps only its times and generation until it
        // ages out. A pending interval also carries the compact call shape.
        readonly List<PeerListening> recent=new List<PeerListening>();
        readonly AmbientTimeline ambient=new AmbientTimeline();
        internal readonly CallTransition Sequence=new CallTransition();
        readonly PassiveActivity passive=new PassiveActivity();
        PeerTrack single;
        double[] activity,measuredActivity,eligibility;
        int stimulus=-1,trialAction;
        double predicted,initialDistance,recognition,trialRecognition,overlapUntil;
        PlumageMemory trialPeer;
        PointF? observer,trialOrigin;
        PointF approachTarget;
        double approachScale;
        bool awaitingMotion;
        internal readonly SelfMotionHistory SelfMotion=new SelfMotionHistory();
        public double Interest,ReplyBias,Familiarity;
        public double ApproachValue,CallValue,PairInterest;
        public Place? NearestPerch;
        public int Focus {get{return focus;}}
        void ClearFocus(){visits.Clear();focus=trial=stimulus=-1;activity=measuredActivity=eligibility=null;trialPeer=null;observer=null;NearestPerch=null;PairInterest=ApproachValue=CallValue=Interest=ReplyBias=Familiarity=chooseAt=0;}
        void LoseView(){seen.Clear();ClearFocus();}
        void ResetPairing(){
            generation++;recent.Clear();ambient.Clear();passive.Clear();Sequence.Interrupt();
            motionTimes.Clear();motionRun=null;motionPeer=null;sharedView=false;
            heardVoice=null;heardAt=-1000;trial=-1;
        }
        public void Clear(){LoseView();SelfMotion.Clear();solo=Uncertain;ResetPairing();Sequence.Clear();single=null;observed=-1000;overlapUntil=0;presence.Clear();current=null;room.Clear();}
        internal void InterruptApproach(){if(trialAction==SocialCircuit.Approach){trial=-1;eligibility=null;}}
        public void BeginAction(Bird bird,int action){
            double now=bird.ObservationTime;
            if(now<overlapUntil)return;
            if(trial>=0&&now-called<=8){
                if(trialAction!=action){trial=-1;overlapUntil=now+3;}
                return;
            }
            trial=solo==focus&&focus>=0&&single!=null&&now-observed<=8?focus:-1;
            if(trial<0||!seen.TryGetValue(trial,out trialPeer)||trialPeer==null){trial=-1;return;}
            trialAction=action;called=now;baseline=0;awaitingMotion=action==SocialCircuit.Approach;
            if(awaitingMotion){
                trialOrigin=SelfMotion.HasSamples?SelfMotion.At(DateTime.UtcNow):(now-observed<=.40?observer:null);
                if(!trialOrigin.HasValue||!bird.Moving||bird.Room.Blocked){trial=-1;return;}
                approachTarget=single.Sight.Centre;approachScale=Math.Max(32,single.Sight.Bounds.Height);
                initialDistance=Distance(trialOrigin.Value,approachTarget);
            }
            eligibility=activity==null?null:(double[])activity.Clone();
            passive.Clear();
            single.DuringTrial(now);
            trialRecognition=recognition;
            predicted=bird.Mind.Peers.Circuit.Predict(action,eligibility,trialPeer,trialRecognition);
        }
        static double Distance(PointF a,PointF b){return Math.Sqrt(Math.Pow(a.X-b.X,2)+Math.Pow(a.Y-b.Y,2));}
        // Assigning a sound to one individual requires a stable single track.
        // The presence of any possible source is a separate, weaker observation.
        bool CurrentClip(Bird bird,WordClock clock,out double start,out double end){
            double now=bird.ObservationTime;
            return clock.TryClip(out start,out end)&&!bird.Paused&&bird.Action!=Act.Uyuyor&&
                observed>=0&&now>=observed&&CameraTimeline.WithinGap(now,observed,8)&&
                VisualClock.By(end,now)&&CameraTimeline.WithinGap(now,end,8);
        }
        internal bool PeerDuring(Bird bird,WordClock clock){
            double start,end;
            if(!CurrentClip(bird,clock,out start,out end))return false;
            foreach(var span in presence){
                if(!clock.ByEnd(span.From))break;
                if(VisualClock.By(start,span.Through+.25))return true;
            }
            return false;
        }
        // Anonymous camera captures share a monotonic clock with the microphone.
        // Screen scans are independent and can miss the whole appearance of a
        // second possible source. Never save a face, an identity or an image.
        struct RoomSample {internal double At;internal bool Face;}
        readonly List<RoomSample> room=new List<RoomSample>();
        const double RoomHistory=VisualLifetime+Hearing.MaximumClip/(double)Acoustics.Rate+CameraTimeline.SightTimeout;
        internal void RoomView(double at,bool face){
            if(!(at>=0)||double.IsInfinity(at))return;
            int n=room.Count;
            if(n!=0&&at<=room[n-1].At){
                // Only fresh observations can extend coverage. If an identical
                // stamp is contradictory, keep the possible competing source.
                if(at==room[n-1].At&&face)room[n-1]=new RoomSample{At=at,Face=true};
                return;
            }
            while(room.Count!=0&&!CameraTimeline.WithinGap(at,room[0].At,RoomHistory))room.RemoveAt(0);
            room.Add(new RoomSample{At=at,Face=face});
        }
        bool SharedDuring(PeerListening clip,bool present){
            if(clip.Shared)return true;
            if(!clip.DeviceTime.HasValue)return present;
            var clock=clip.DeviceTime.Value;
            double start,end;
            if(!clock.TryClip(out start,out end))return present;
            // Last observation at onset, then each independent capture through
            // the end. A new empty frame closes the preceding positive view.
            double last=double.NegativeInfinity;
            bool face=false,covered=false,laterFace=false;
            foreach(var sample in room){
                if(!clock.ByEnd(sample.At)){
                    if(sample.Face)laterFace=true;
                    continue;
                }
                if(clock.ByStart(sample.At)){
                    last=sample.At;face=sample.Face;covered=!face;
                    continue;
                }
                if(sample.Face)return true;
                if(face&&CameraTimeline.WithinSight(start,last))return true;
                covered=covered&&CameraTimeline.WithinSight(sample.At,last);
                last=sample.At;face=false;
            }
            if(face&&CameraTimeline.WithinSight(start,last))return true;
            // Discount a later arrival only with continuous coverage and at
            // least one frame in the sound itself. A pre-clip frame can
            // still be fresh even if the whole clip was missed.
            bool observedDuring=covered&&VisualClock.By(start,last)&&CameraTimeline.WithinSight(end,last);
            return present&&!(laterFace&&observedDuring);
        }
        public PeerListening Listening(Bird bird,WordClock clock,WordClock? deviceTime=null){
            double start,end;
            if(solo==Uncertain||!CurrentClip(bird,clock,out start,out end)||!clock.ByStart(since))return null;
            var clip=new PeerListening{Generation=generation,Start=start,At=end,DeviceTime=deviceTime};
            clip.Shared=solo>=0&&SharedDuring(clip,bird.PersonSeen);
            return clip;
        }
        public void Heard(Bird bird,PeerListening exposure,byte[] sound){
            double now=bird.ObservationTime;
            if(exposure==null||sound==null||sound.Length!=PeerCall.Bands*PeerCall.Phases||
                exposure.Generation!=generation||now<observed||
                !VisualClock.By(exposure.At,now)||!CameraTimeline.WithinGap(now,exposure.At,8)||
                !CameraTimeline.WithinGap(now,observed,8)||bird.Paused||bird.Action==Act.Uyuyor)return;
            // Compare samples, not a similarity score. A different interval
            // remains eligible even if its shape is identical.
            for(int i=recent.Count-1;i>=0;i--){
                var clip=recent[i];
                if(!CameraTimeline.WithinGap(now,clip.At,8)){recent.RemoveAt(i);continue;}
                if(clip.SameSamples(exposure))return;
            }
            recent.Add(exposure);
            Sequence.Observe(exposure,sound,now);
            if(!VisualClock.By(exposure.At,observed))exposure.Sound=(byte[])sound.Clone();
            else Associate(bird,exposure,sound);
        }
        bool RememberCurrentVoice(PeerListening exposure,byte[] sound){
            // Descriptors can finish out of order. When two windows end
            // together, the shorter window describes the more recent interval.
            double elapsedSamples=(exposure.At-heardAt)*Acoustics.Rate;
            if(elapsedSamples<=-.5||elapsedSamples<.5&&exposure.Start<=heardStart)return false;
            heardAt=exposure.At;heardStart=exposure.Start;heardVoice=(byte[])sound.Clone();
            return true;
        }
        void Associate(Bird bird,PeerListening exposure,byte[] sound){
            var memory=bird.Mind.Peers;
            if(solo==Empty){ambient.Observe(memory.Ambient,sound,exposure.Start,exposure.At);return;}
            if(single==null||solo!=single.Id)return;
            var peer=memory.Identify(single,sound,new PlumageMemory[0],false);
            if(peer==null)return;
            double evidence=memory.VoiceEvidence(peer,sound);
            bool shared=SharedDuring(exposure,bird.PersonSeen);
            if(shared&&evidence<=.6)return;
            bool eligible=!shared&&peer.VisitStart>=0&&(single.Samples>=3||evidence>.45)&&PeerCall.Evidence(memory.Ambient,sound)<.5;
            if(!shared&&!VisualClock.By(motionSince,exposure.Start)){
                // Only a completed pair can survive a later arrival. Require
                // independent camera coverage, and never replay attention,
                // passive activity or a response in the subsequent interval.
                if(eligible&&motionPeer==peer&&!SharedDuring(exposure,true)&&
                    motionTimes.Any(m=>MatchesMotion(exposure,m)))
                    PeerCall.Record(peer.Calls,sound,peer.VisitStart);
                return;
            }
            // Freeze the independently known strength before this clip can
            // contribute a vote. Older clips still have their own time span.
            if(trial!=solo&&VisualClock.By(single.LastTrialAt,exposure.Start))
                passive.Hear(single,peer,exposure,evidence);
            if(shared){
                RememberCurrentVoice(exposure,sound);
                return;
            }
            if(RememberCurrentVoice(exposure,sound))seen[solo]=peer;
            if(eligible){
                if(motionPeer==peer&&motionTimes.Any(m=>MatchesMotion(exposure,m)))
                    PeerCall.Record(peer.Calls,sound,peer.VisitStart);
                else{
                    // A fast decoder may finish before the matching movement.
                    // Retain the descriptor only, without replaying recognition
                    // or scoring a second social response when motion arrives.
                    exposure.AwaitingMotion=peer;
                    exposure.Sound=(byte[])sound.Clone();
                }
            }
            if(trial==solo&&!awaitingMotion&&VisualClock.By(called,exposure.Start)&&
                exposure.At>=called+.35&&exposure.At-called<=8)
                baseline=Math.Max(baseline,evidence);
        }
        bool MatchesMotion(PeerListening clip,Movement movement){
            if(!CameraTimeline.WithinGap(clip.At,movement.At,MotionBefore)||
                !CameraTimeline.WithinGap(movement.At,clip.At,MotionAfter)||
                !VisualClock.By(movement.Run.From,clip.Start)||VisualClock.By(movement.Run.Until,clip.At))return false;
            if(!clip.DeviceTime.HasValue)return movement.Run==motionRun;
            double start,end;
            var clock=clip.DeviceTime.Value;
            if(!clock.TryClip(out start,out end))return movement.Run==motionRun;
            // Project only elapsed time, never an absolute simulation timestamp,
            // onto the microphone clock. Check the entire movement, including
            // the first pose of a slow change and the gap to the sound.
            double at=double.IsNaN(movement.DeviceAt)?end+(movement.At-clip.At):movement.DeviceAt;
            double from=Math.Min(start,at-(movement.At-movement.From));
            double until=Math.Max(end,at);
            double slack=VisualClock.RoundingAllowance(clip.At)+VisualClock.RoundingAllowance(end);
            // Never fill in missing context after a long pose interval, a
            // discontinuous clock, or expiry of anonymous room observations.
            if(!(from>=0)||at-end>MotionAfter+slack||end-at>MotionBefore+slack||
                room.Count>0&&room[room.Count-1].At-from>RoomHistory-CameraTimeline.SightTimeout+slack)return false;
            bool face=false;
            double last=double.NegativeInfinity;
            foreach(var sample in room){
                if(sample.At-until>slack)break;
                if(sample.At-from<=slack){
                    last=sample.At;face=sample.Face;
                }else if(sample.Face)return false;
            }
            return !face||!CameraTimeline.WithinSight(from,last);
        }
        // A delayed pose can predate the person currently visible to the
        // camera. Resolve the last fresh room observation at pose acquisition.
        // Without coverage an unaccounted source still interrupts the run.
        bool SharedPose(bool present,double at,out double clearAge){
            clearAge=double.NaN;
            if(!(at>=0)||double.IsInfinity(at))return present;
            bool later=false;
            for(int i=room.Count-1;i>=0;i--){
                var sample=room[i];
                if(!VisualClock.By(sample.At,at)){later|=sample.Face;continue;}
                if(!CameraTimeline.WithinSight(at,sample.At))break;
                if(sample.Face||present&&!later)return true;
                // The first clear camera frame can precede the next desktop
                // scan. Only backdate across continuous room observations.
                if(sharedView){
                    double first=sample.At;
                    while(i>0){
                        var prior=room[--i];
                        if(!CameraTimeline.WithinSight(first,prior.At))break;
                        if(prior.Face){clearAge=Math.Max(0,at-first);break;}
                        first=prior.At;
                    }
                }
                return false;
            }
            return present;
        }
        void ObserveMotion(PlumageMemory peer,bool present,double now,double deviceAt){
            double clearAge,measured=single.SampleAt??now;
            deviceAt-=now-measured;
            bool shared=SharedPose(present,deviceAt,out clearAge);
            // A movement starting in the last shared frame cannot confirm
            // a sound from the next uninterrupted single-source interval.
            if(shared||sharedView||peer!=motionPeer){
                if(!shared&&sharedView&&peer==motionPeer&&clearAge>=0)
                    motionSince=Math.Max(motionSince,measured-clearAge-VisualClock.RoundingAllowance(deviceAt));
                else if(shared||sharedView||motionPeer!=null)motionSince=now;
                if(peer!=motionPeer)motionTimes.Clear();
                else if(motionRun!=null)motionRun.Until=now;
                motionRun=null;motionPeer=peer;
            }
            sharedView=shared;
            // A descriptor can arrive up to one visual lifetime late.
            while(motionTimes.Count>0&&!CameraTimeline.WithinGap(now,motionTimes.Peek().At,VisualLifetime+MotionBefore))
                motionTimes.Dequeue();
            var movement=new Movement();
            bool moved=!shared&&peer!=null&&single.MotionSince(motionSince);
            if(moved){
                if(motionRun==null)motionRun=new SoloRun{From=motionSince};
                movement=new Movement{From=single.MovementFrom.Value,At=single.SampleAt.Value,DeviceAt=deviceAt,Run=motionRun};
                motionTimes.Enqueue(movement);
            }
            foreach(var clip in recent){
                if(clip.AwaitingMotion==null)continue;
                if(!shared&&peer==clip.AwaitingMotion&&VisualClock.By(motionSince,clip.Start)&&!SharedDuring(clip,false)){
                    if(!moved||!MatchesMotion(clip,movement))continue;
                    PeerCall.Record(peer.Calls,clip.Sound,peer.VisitStart);
                }
                clip.Sound=null;clip.AwaitingMotion=null;
            }
        }
        public PeerTrack Attend(Bird bird,PeerTrack[] visible,int detections=-1,PointF? origin=null,double frameAge=0,DateTime frameUtc=default(DateTime),double deviceAt=double.NaN){
            if(bird.Action==Act.Uyuyor||bird.Paused){Clear();return null;}
            if(detections<0)detections=visible.Length;
            double now=bird.ObservationTime-frameAge;
            if(!(frameAge>=0&&frameAge<=VisualLifetime&&now>=0&&now>=observed)||double.IsInfinity(now)){Clear();return null;}
            int context=detections==0?Empty:detections==1&&visible.Length==1?visible[0].Id:Uncertain;
            bool gap=!CameraTimeline.WithinGap(now,observed,8);
            if(gap)presence.Clear();
            while(presence.Count>0&&now-presence.Peek().Through>8.25)presence.Dequeue();
            if(context!=solo||gap){
                current=null;
                ResetPairing();motionSince=since=now;
            }
            if(context==Empty)ambient.Advance(now);
            if(detections>0||visible.Length>0){
                if(current==null){current=new Presence{From=now};presence.Enqueue(current);}
                current.Through=now;
            }else current=null;
            observed=now;solo=context;single=solo>=0?visible[0]:null;observer=origin;
            passive.Advance(now);
            // A new composite view can still contain the same peer sample.
            // Movement observed with several possible sources cannot later
            // become a fresh single-bird observation when another disappears.
            foreach(var track in visible)track.ReadSampleTime(frameUtc,now,frameAge);
            for(int i=0;i<recent.Count;){
                var clip=recent[i];
                if(!CameraTimeline.WithinGap(now,clip.At,8)){recent.RemoveAt(i);continue;}
                i++;
                if(clip.Sound==null||clip.AwaitingMotion!=null||!VisualClock.By(clip.At,now))continue;
                var shape=clip.Sound;clip.Sound=null;
                Associate(bird,clip,shape);
            }
            // Only recognition uses the latest descriptor. Passive overlap
            // is measured independently against the source time of each clip.
            var currentVoice=now-heardAt<=8?heardVoice:null;
            if(now-heardAt>8)heardVoice=null;
            if(visible.Length==0){LoseView();return null;}
            var ids=new HashSet<int>(visible.Select(t=>t.Id));
            foreach(int id in seen.Keys.Where(id=>!ids.Contains(id)).ToArray()){seen.Remove(id);visits.Remove(id);}
            foreach(var t in visible){
                if(!visits.ContainsKey(t.Id))visits[t.Id]=0;
                var occupied=seen.Where(p=>p.Key!=t.Id&&p.Value!=null).Select(p=>p.Value).ToArray();
                var peer=bird.Mind.Peers.Identify(t,t.Id==solo?currentVoice:null,occupied,t.SampleAt.HasValue);
                if(t.SampleAt.HasValue)t.Confirm(peer);
                if(t.Id==trial){
                    if(t.SampleAt.HasValue&&t.SampleAt.Value>t.LastTrialAt)t.DuringTrial(t.SampleAt.Value);
                }
                else{
                    double seconds=t.PassiveSeconds(peer,!gap&&seen.ContainsKey(t.Id));
                    if(t==single)passive.Observe(t,peer,seconds);
                    else if(seconds>0)peer.ObserveBackground(t.Motion,seconds);
                }
                seen[t.Id]=peer;
                if(peer!=null&&t.SampleAt.HasValue&&(peer.MotionSamples<3||t.Samples>=3))peer.See(t,t.SampleAt.Value);
                if(t==single)ObserveMotion(peer,bird.PersonSeen,now,deviceAt);
            }
            if(trial!=-1&&(solo!=trial||(single.SampleAt??now)-called>10||seen[trial]!=trialPeer))trial=-1;
            foreach(var t in visible){
                var family=seen[t.Id];if(family==null)continue;
                if(t.Id==trial){
                    // A composite frame can still show the last pose from
                    // before the call. Only a new capture can supply a reply.
                    if(!t.SampleAt.HasValue||VisualClock.By(t.SampleAt.Value,called))continue;
                    double measuredAt=t.SampleAt.Value;
                    if(awaitingMotion){
                        // Compare the body's displacement against the originally seen location.
                        // A moving partner, flapping in place or turning one's head cannot supply it.
                        var position=frameUtc!=DateTime.MinValue&&t.Sight.CapturedUtc!=frameUtc?
                            SelfMotion.At(t.Sight.CapturedUtc):origin;
                        if(!position.HasValue||measuredAt-called>8){InterruptApproach();continue;}
                        double gain=initialDistance-Distance(position.Value,approachTarget);
                        if(gain<.10*approachScale)continue;
                        if(Distance(approachTarget,t.Sight.Centre)>.10*approachScale){
                            // Both moved in the unobserved interval; their order is unknown.
                            InterruptApproach();continue;
                        }
                        awaitingMotion=false;called=measuredAt;baseline=0;
                        trialOrigin=position;initialDistance=Distance(position.Value,t.Sight.Centre);
                        continue;
                    }
                    if(trialAction==SocialCircuit.Call)baseline=Math.Max(baseline,t.Motion);
                    if(VisualClock.By(called+5,measuredAt)){
                        double outcome;
                        if(trialAction==SocialCircuit.Call){
                            family.Trials=.88*family.Trials+1;family.Following=.88*family.Following+baseline;
                            outcome=1.5*(baseline-family.Background)-.18;
                        }else{
                            // Keep Jako's starting position fixed so his own travel cannot count as a reply.
                            double toward=(initialDistance-Distance(trialOrigin.Value,t.Sight.Centre))/approachScale;
                            family.ApproachOutcome(toward,trialRecognition);
                            outcome=Math.Max(-1,Math.Min(1,toward))+baseline-.09;
                        }
                        bird.Mind.Peers.Circuit.Learn(bird,trialAction,eligibility,trialPeer,trialRecognition,predicted,outcome);trial=-1;eligibility=null;
                        // The closing sample cannot train the usual activity level,
                        // but it can mark the start of the next passive interval.
                        t.PassiveSeconds(family,false);
                        if(t==single)passive.Observe(t,family,0);
                    }
                }
            }
            var chosen=visible.FirstOrDefault(t=>t.Id==focus);
            if(chosen==null||bird.Time>=chooseAt){
                var orient=MotorPool.Alternatives(bird,visible.Length);
                for(int i=0;i<visible.Length;i++){
                    var t=visible[i];
                    var family=seen[t.Id];double familiarity=family==null?0:family.Encounters;
                    double known=family==null?0:family.Following/(1+family.Trials)-family.Background;
                    orient.Project(i,bird.Curiosity/(1+familiarity));
                    orient.Project(i,t.Motion);orient.Project(i,bird.Social,known);
                    orient.Project(i,visits[t.Id]/(1.0+visits[t.Id]),-1);
                }
                int fired=orient.Recruit(bird);
                if(fired>=0)chosen=visible[fired];
                // A quiet orienting pool does not interrupt the measured
                // interval between two sightings of the same visible body.
                if(chosen==null){ClearFocus();return null;}
                chooseAt=bird.Time+3+Life.Roll(bird)*3;
                focus=chosen.Id;visits[focus]+=1;
            }
            var memory=seen[chosen.Id];double encounters=memory==null?1:memory.Encounters;
            double motionMatch=memory==null?0:memory.MotionMatch(chosen);
            double soundMatch=memory!=null&&chosen.Id==solo?bird.Mind.Peers.VoiceEvidence(memory,currentVoice):0;
            double repeatedMotion=memory==null?0:Life.Unit((memory.MotionVisits-1)/3.0);
            Familiarity=.12*Life.Unit((encounters-1)/3)+.43*motionMatch*repeatedMotion+.45*soundMatch*Life.Unit((encounters-1)/3);
            recognition=memory==null?0:.35+2.6*Familiarity;
            var circuit=bird.Mind.Peers.Circuit;
            PairInterest=memory==null?0:memory.PairInterest(bird,Familiarity);
            // A re-render may include a new sound or a change in body state.
            // Re-evaluate the current response, but advance recurrence only
            // from one measured pose to the next.
            if(chosen.Id!=stimulus)measuredActivity=null;
            activity=circuit.Observe(bird,chosen,Familiarity,soundMatch,measuredActivity,PairInterest);
            if(chosen.SampleAt.HasValue)measuredActivity=activity;
            stimulus=chosen.Id;ApproachValue=circuit.Predict(SocialCircuit.Approach,activity,memory,recognition);
            CallValue=circuit.Predict(SocialCircuit.Call,activity,memory,recognition);
            Interest=Life.Unit(.16+(.55*bird.Curiosity+.28*chosen.Motion)/(1+.13*encounters+.12*visits[focus])+.24*chosen.Motion);
            ReplyBias=memory==null?0:memory.Trials/(2+memory.Trials)*(memory.Following/(1+memory.Trials)-memory.Background);
            return chosen;
        }
    }
}
