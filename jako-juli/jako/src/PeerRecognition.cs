using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    // Three successive, level-normalized spectra. Neither a recording nor a transcript.
    public sealed class PeerCall
    {
        internal const int Bands=12, Phases=3;
        public byte[] Shape;
        // Unrounded spectral estimate across independent visits. Older saves
        // and calls heard without any spectral variation need only Shape.
        public double[] VisitMean;
        public int Votes;
        public double LastVote=-1000;
        public AmbientCoverage Coverage;
        internal double Strength {get{return Coverage==null?Votes:Coverage.Samples/(double)AmbientCoverage.Span;}}

        internal PeerCall Snapshot(){
            var copy=(PeerCall)MemberwiseClone();
            copy.Shape=(byte[])Shape.Clone();
            if(VisitMean!=null)copy.VisitMean=(double[])VisitMean.Clone();
            if(Coverage!=null)copy.Coverage=Coverage.Snapshot();
            return copy;
        }

        internal static byte[] Describe(short[] audio,byte[] features)
        {
            if(audio==null||features==null||audio.Length>Acoustics.Rate*2.5)return null;
            return FromSpectrum(WordVoice.Encode(audio,features));
        }

        // Integer weights make pooling independent of summation order. Even
        // 250 frames x 48 bins x 3 ticks at full scale fit comfortably in a long.
        const int RelativeRange=75;
        static readonly long[] levelWeight=Enumerable.Range(0,RelativeRange+1)
            .Select(i=>(long)Math.Round(1e9*Math.Pow(10,-i*84.0/(255*20)))).ToArray();

        internal static byte[] FromSpectrum(byte[] spectrum)
        {
            if(spectrum==null||spectrum.Length%WordVoice.Width!=0)return null;
            int width=WordVoice.Width,frames=spectrum.Length/width;
            var peaks=new int[frames];int peak=0;
            for(int f=0;f<frames;f++){
                for(int k=1;k<width;k++)peaks[f]=Math.Max(peaks[f],spectrum[f*width+k]);
                peak=Math.Max(peak,peaks[f]);
            }
            if(peak<85)return null;
            var voiced=Enumerable.Range(0,frames).Where(f=>peaks[f]>=peak-55).ToArray();
            if(voiced.Length<7)return null;
            var sums=new long[Bands*Phases];int tonal=0;
            for(int i=0;i<voiced.Length;i++){
                // One frame spans three ticks, so each third lasts exactly
                // voiced.Length ticks. A boundary frame contributes on both
                // sides in proportion to overlap but counts only once below.
                int start=i*Phases,phase=start/voiced.Length;
                int left=Math.Min(Phases,(phase+1)*voiced.Length-start);
                int f=voiced[i],bright=0,dominant=0;
                for(int k=0;k<width-1;k++){
                    // Zero also encodes silence. At a quiet peak it can
                    // fall inside the relative range, but it carries no
                    // measured energy to share between the phases.
                    int level=spectrum[f*width+1+k];
                    if(level==0)continue;
                    int relative=level-peaks[f];
                    if(relative==0)dominant=k;
                    if(relative>-30)bright++;
                    if(relative < -RelativeRange)continue;
                    int slot=phase*Bands+k/4;
                    long weight=levelWeight[-relative];
                    sums[slot]+=left*weight;
                    if(left<Phases)sums[slot+Bands]+=(Phases-left)*weight;
                }
                if(bright<=13&&dominant>=7)tonal++;
            }
            if(tonal<voiced.Length*.45)return null;
            var shape=new byte[sums.Length];
            for(int p=0;p<Phases;p++){
                int at=p*Bands;long total=0;
                for(int b=0;b<Bands;b++)total+=sums[at+b];
                for(int b=0;b<Bands;b++)shape[at+b]=(byte)Math.Round(255.0*sums[at+b]/total);
            }
            return shape;
        }
        internal double Distance(byte[] shape)
        {
            var mean=Coverage==null?VisitMean:Coverage.Mean;
            double sum=0;
            // Rounding each band separately can change the total of a
            // third. Give each third equal weight using its actual mass.
            // Cross products keep equal proportions exact for byte codes.
            for(int start=0;start<Bands*Phases;start+=Bands){
                double a=0,b=0;
                for(int i=start;i<start+Bands;i++){
                    a+=mean==null?Shape[i]:mean[i];
                    b+=shape[i];
                }
                // The encoder always measures every third. Guard against
                // an empty third in a stored array without dividing by zero.
                if(a==0||b==0){
                    if(a!=b)sum+=1;
                    continue;
                }
                double difference=0;
                for(int i=start;i<start+Bands;i++)
                    difference+=Math.Abs((mean==null?Shape[i]:mean[i])*b-shape[i]*a);
                sum+=difference/(2*a*b);
            }
            return Math.Min(1,sum/Phases);
        }
        internal static double Evidence(List<PeerCall> sounds,byte[] shape)
        {
            if(shape==null||shape.Length!=Bands*Phases)return 0;
            double best=0;
            foreach(var sound in sounds){
                // Even a perfect spectral match cannot exceed this weight.
                double ceiling=Math.Min(1,sound.Strength/3);
                if(ceiling<=best)continue;
                best=Math.Max(best,ceiling*Math.Max(0,1-sound.Distance(shape)/.42));
                if(best==1)break;
            }
            return best;
        }
        static PeerCall Nearest(List<PeerCall> sounds,byte[] shape,bool copyOnWrite=false)
        {
            int closest=-1;
            double best=double.PositiveInfinity,second=double.PositiveInfinity;
            for(int i=0;i<sounds.Count;i++){
                double distance=sounds[i].Distance(shape);
                if(distance<best){second=best;best=distance;closest=i;}
                else second=Math.Min(second,distance);
            }
            // A new family provides no evidence against any older one.
            // Dropping a room match here could make a shared sound seem unique.
            const double tolerance=1e-14; // Roundoff when averaging three fractions.
            if(best>.36+tolerance){
                var added=new PeerCall{Shape=(byte[])shape.Clone()};
                sounds.Add(added);return added;
            }
            if(second-best<=tolerance)return null;
            if(copyOnWrite)sounds[closest]=sounds[closest].Snapshot();
            return sounds[closest];
        }
        internal static void Record(List<PeerCall> sounds,byte[] shape,double vote)
        {
            if(!(vote>=0&&vote<=1e12)||shape==null||shape.Length!=Bands*Phases)return;
            var closest=Nearest(sounds,shape);
            if(closest==null||vote<=closest.LastVote)return;
            closest.LastVote=vote;closest.Votes=Math.Min(100,closest.Votes+1);
            if(closest.VisitMean==null){
                if(closest.Shape.SequenceEqual(shape))return;
                closest.VisitMean=Array.ConvertAll(closest.Shape,x=>(double)x);
            }
            closest.Blend(closest.VisitMean,shape,.25);
        }
        internal static void RecordAmbient(List<PeerCall> sounds,byte[] shape,double at,bool copyOnWrite=false){
            if(!(at>=0&&at<=1e12)||shape==null||shape.Length!=Bands*Phases)return;
            long t=(long)Math.Round(at*Acoustics.Rate);
            var sound=Nearest(sounds,shape,copyOnWrite);
            if(sound==null)return;
            if(sound.Coverage==null){
                // Old saves retain only the index of the last 45 s bucket.
                // Credit only time demonstrably beyond that bucket.
                bool legacy=sound.Votes>0;
                if(legacy&&t/AmbientCoverage.Span<sound.LastVote)return;
                long anchor=legacy?Math.Min(t,((long)sound.LastVote+1)*AmbientCoverage.Span):t;
                sound.Coverage=new AmbientCoverage{From=anchor,Through=anchor,PriorEnd=legacy?anchor:0,
                    Samples=Math.Max(1,sound.Votes)*AmbientCoverage.Span,Mean=Array.ConvertAll(sound.Shape,x=>(double)x)};
            }
            var coverage=sound.Coverage;
            long added=coverage.Extend(t);
            sound.LastVote=coverage.Through/AmbientCoverage.Span;
            sound.Votes=(int)(coverage.Samples/AmbientCoverage.Span);
            if(added==0)return;
            double gain=1-Math.Pow(.75,added/(double)AmbientCoverage.Span);
            sound.Blend(coverage.Mean,shape,gain);
        }

        // Distance compares proportions within each third. Learn in
        // those same units while keeping the legacy byte-scale mean.
        // For old and new totals a,b the incoming share after blending
        // is step*b / ((1-step)*a + step*b). Solve for the desired gain.
        // This keeps every stored channel a convex mix of valid codes.
        void Blend(double[] mean,byte[] incoming,double gain){
            for(int start=0;start<Bands*Phases;start+=Bands){
                double a=0,b=0;
                for(int i=start;i<start+Bands;i++){
                    a+=mean[i];b+=incoming[i];
                }
                // A blank legacy third has no proportions to compare.
                // Keep its existing fade in or out and never invent mass.
                double step=a>0&&b>0&&a!=b?gain*a/((1-gain)*b+gain*a):gain;
                for(int i=start;i<start+Bands;i++){
                    mean[i]+=step*(incoming[i]-mean[i]);
                    Shape[i]=AmbientCoverage.Rounded(mean[i]);
                }
            }
        }
        internal static bool Valid(List<PeerCall> sounds,bool ambient=false){
            return sounds!=null&&sounds.All(s=>s!=null&&s.Shape!=null&&s.Shape.Length==Bands*Phases
                &&s.Votes>=1&&s.Votes<=100&&s.LastVote>=0&&s.LastVote<=1e12
                &&(s.VisitMean==null||!ambient&&AmbientCoverage.ValidMean(s.VisitMean,s.Shape))
                &&(s.Coverage==null||ambient&&s.Coverage.Valid(s)));
        }
    }

    // Only the current uninterrupted, single-source observation is eligible
    // for a late sound. Keep scalar levels and times, never frames or audio.
    internal sealed class PassiveActivity
    {
        struct Level
        {
            public double From,Through,Value;
            public Level(double from,double through,double value){From=from;Through=through;Value=value;}
        }
        readonly LinkedList<Level> measured=new LinkedList<Level>();
        readonly List<Level> pending=new List<Level>();
        PlumageMemory owner;
        bool mesh,stamped;
        double since;
        internal void Clear(){
            measured.Clear();pending.Clear();owner=null;
        }
        internal void Advance(double now){
            // A late decoder can only reach the last visual lifetime. A
            // pending sound may still overlap an interval ending one lifetime
            // behind the composite view and beginning another one earlier.
            while(measured.First!=null&&measured.First.Value.Through<=now-PeerAttention.VisualLifetime)
                measured.RemoveFirst();
            for(int i=pending.Count-1;i>=0;i--)
                if(pending[i].Through<=now-2*PeerAttention.VisualLifetime)pending.RemoveAt(i);
        }
        bool Matches(PeerTrack track,PlumageMemory peer){
            return owner!=null&&peer==owner&&mesh==track.Sight.MeshSample&&
                stamped==(track.Sight.CapturedUtc!=DateTime.MinValue);
        }
        internal void Hear(PeerTrack track,PlumageMemory peer,PeerListening clip,double strength){
            if(!(strength>0)||!Matches(track,peer)||!VisualClock.By(since,clip.Start))return;
            var sound=new Level(clip.At,clip.At+4,strength);
            Raise(sound,clip.At);
            if(measured.Last==null||sound.Through>measured.Last.Value.Through)pending.Add(sound);
        }
        internal void Observe(PeerTrack track,PlumageMemory peer,double seconds){
            if(peer==null||!track.SampleAt.HasValue){
                if(!Matches(track,peer))Clear();
                return;
            }
            double end=track.SampleAt.Value,from=end-seconds;
            if(!Matches(track,peer)||seconds<=0){
                Clear();owner=peer;since=end;mesh=track.Sight.MeshSample;
                stamped=track.Sight.CapturedUtc!=DateTime.MinValue;
            }
            if(seconds<=0)return;
            peer.ObserveBackground(track.Motion,seconds);
            measured.AddLast(new Level(from,end,track.Motion));
            for(int i=pending.Count-1;i>=0;i--){
                var sound=pending[i];
                Raise(sound,Math.Max(from,sound.From));
                if(sound.Through<=end)pending.RemoveAt(i);
            }
        }
        // The background is an exponential average. Add only the part above
        // the strongest signal already integrated, decayed through subsequent
        // measured time. Split at sound boundaries so overlap is credited once.
        void Raise(Level sound,double from){
            double later=0;
            var node=measured.Last;
            while(node!=null&&node.Value.Through>from){
                var span=node.Value;var previous=node.Previous;
                double a=Math.Max(span.From,from),b=Math.Min(span.Through,sound.Through);
                if(b>a&&sound.Value>span.Value){
                    owner.RaiseBackground(sound.Value-span.Value,b-a,later+(span.Through-b));
                    if(a>span.From)measured.AddBefore(node,new Level(span.From,a,span.Value));
                    if(b<span.Through)measured.AddAfter(node,new Level(b,span.Through,span.Value));
                    node.Value=new Level(a,b,sound.Value);
                }
                later+=span.Through-span.From;node=previous;
            }
        }
    }

    public sealed class PlumageMemory
    {
        public double[] Colors;
        public double Encounters,Trials,Following,Background;
        // Keep the former 7% gain over one nominal 1.8-second desktop scan.
        // Motion describes the interval between distinct views; a recently
        // heard call can contribute only during its own evidence window.
        internal void ObserveBackground(double motion,double seconds){
            Background+=(motion-Background)*(1-Math.Pow(.93,seconds/1.8));
        }
        internal void RaiseBackground(double extra,double seconds,double after){
            Background=Life.Unit(Background+extra*(1-Math.Pow(.93,seconds/1.8))*Math.Pow(.93,after/1.8));
        }
        public double LastSeen=-1000,VisitStart=-1000;
        public double Attachment,LastBondVisit=-1;
        internal void ApproachOutcome(double toward,double recognition)
        {
            if(VisitStart<0||VisitStart<=LastBondVisit||Encounters<2||recognition<1||Math.Abs(toward)<.12)return;
            LastBondVisit=VisitStart;
            Attachment+=.11*(Math.Max(-1,Math.Min(1,toward))-Attachment);
        }
        internal double PairInterest(Bird bird,double familiarity)
        {
            if(bird.Sex==BirdSex.Male)
                return bird.Reproduction.Motivation(bird)*familiarity*Math.Max(0,Attachment);
            double maturity=Life.Unit((bird.AgeDays/365.25-3)/2);
            return maturity*familiarity*Math.Max(0,Attachment)*bird.Health*
                (1-bird.Stress)*(1-Math.Max(bird.Thirst,bird.Hunger));
        }
        public int MotionSamples,MotionVisits;
        // Optional for old and fully observed records. Once support differs,
        // preserve separate counts in the same order as Movement[3..5].
        public int[] RegionSamples;
        internal int MotionMask {get{return PeerTrack.Supported(RegionSamples);}}
        public double LastMotionVisit=-1000;
        public double[] Movement=new double[6];
        public double[] ActionSynapses=new double[2];
        public List<PeerCall> Calls=new List<PeerCall>();
        // Acquisition clocks are transient. A second view is allowed to keep
        // a subject visible, but the same capture never updates its memory twice.
        DateTime lastObservation,motionAnchor;
        long motionWindow=-1;
        internal void See(PeerTrack track,double now)
        {
            if(track.Sight.Fragment)return;
            var stamp=track.Sight.CapturedUtc;
            if(stamp!=DateTime.MinValue){
                if(stamp<=lastObservation)return;
                lastObservation=stamp;
            }
            if(now-LastSeen>=45||LastSeen<0){
                Encounters=Math.Min(10000,Encounters+1);VisitStart=now;
                // A single colour outlier must not pull an existing memory
                // along. Refine it only once per visit with corroborating motion.
                if(MotionSamples>=3&&track.Samples>=3&&track.ConsistentColour&&
                    MotionDifference(track)<.16&&ParrotSight.Difference(Colors,track.StablePigment)<.22){
                    double gain=1/Math.Min(24,Encounters);
                    for(int i=0;i<Colors.Length;i++)Colors[i]+=gain*(track.StablePigment[i]-Colors[i]);
                }
            }
            LastSeen=now;
            if(track.Samples<3)return;
            if(stamp!=DateTime.MinValue){
                var pose=track.PoseStamp;
                if(pose==DateTime.MinValue||pose>stamp)return;
                stamp=pose;
                if(motionAnchor==DateTime.MinValue)motionAnchor=stamp;
                // One estimate per two seconds of source time, irrespective of
                // render or polling frequency. Never fill a gap with samples.
                long window=(stamp-motionAnchor).Ticks/(2*TimeSpan.TicksPerSecond);
                if(window<=motionWindow)return;
                motionWindow=window;
            }
            if(LastMotionVisit!=VisitStart){MotionVisits=Math.Min(10000,MotionVisits+1);LastMotionVisit=VisitStart;}
            int measured=track.MotionMask;
            if(measured!=PeerTrack.AllRegions&&RegionSamples==null)RegionSamples=new[]{MotionSamples,MotionSamples,MotionSamples};
            for(int i=0;i<Movement.Length;i++){
                int count=MotionSamples;
                if(i>=3&&RegionSamples!=null){
                    if((measured&(1<<(i-3)))==0)continue;
                    count=RegionSamples[i-3];
                    RegionSamples[i-3]=Math.Min(10000,count+1);
                }
                double rate=1.0/Math.Min(24,count+1);
                Movement[i]+=rate*(track.Movement[i]-Movement[i]);
            }
            MotionSamples=Math.Min(10000,MotionSamples+1);
        }
        internal double MotionDifference(PeerTrack track,int mask=PeerTrack.AllRegions)
        {
            mask&=MotionMask&track.MotionMask;
            double gross=0,local=0;
            for(int i=0;i<3;i++)gross+=Math.Pow(Movement[i]-track.Movement[i],2);
            if((mask&PeerTrack.Colour)!=0)gross+=Math.Pow(Movement[3]-track.Movement[3],2);
            if((mask&PeerTrack.Head)!=0)local+=Math.Pow(Movement[4]-track.Movement[4],2);
            if((mask&PeerTrack.Body)!=0)local+=Math.Pow(Movement[5]-track.Movement[5],2);
            return Math.Max(Math.Sqrt(gross/4),Math.Sqrt(local/2));
        }
        internal double MotionMatch(PeerTrack track){
            if(MotionSamples<3||track.Samples<3)return 0;
            int mask=MotionMask&track.MotionMask;
            int count=3+(mask&1)+((mask>>1)&1)+((mask>>2)&1);
            return (count/6.0)*Life.Unit(1-MotionDifference(track)/.32);
        }
        internal bool Valid(){
            return Colors!=null&&Colors.Length==10&&Colors.All(x=>x>=0&&x<=1)&&Math.Abs(Colors.Sum()-1)<.01
                &&Encounters>=0&&Encounters<=10000&&Trials>=0&&Trials<9&&Following>=0&&Following<=Trials+.00001&&Background>=0&&Background<=1
                &&Math.Abs(Attachment)<=1&&LastBondVisit>=-1&&(LastBondVisit==-1||LastBondVisit<=VisitStart)
                &&MotionSamples>=0&&MotionSamples<=10000&&MotionVisits>=0&&MotionVisits<=10000&&LastMotionVisit>=-1000&&LastMotionVisit<=VisitStart
                &&(RegionSamples==null||RegionSamples.Length==3&&RegionSamples.All(n=>n>=0&&n<=MotionSamples))
                &&Movement!=null&&Movement.Length==6&&Movement.All(x=>x>=0&&x<=1)
                &&ActionSynapses!=null&&ActionSynapses.Length==2&&ActionSynapses.All(x=>Math.Abs(x)<=1.5)
                &&VisitStart>=-1000&&VisitStart<=LastSeen&&LastSeen<=1e12&&PeerCall.Valid(Calls);
        }
    }
    public sealed class PeerMemory
    {
        public List<PlumageMemory> Known=new List<PlumageMemory>();
        public List<PeerCall> Ambient=new List<PeerCall>();
        public SocialCircuit Circuit=new SocialCircuit();
        // A learned call can make a short speech segment ambiguous. This
        // never identifies a talker or writes a new association to the flock.
        internal bool CallOverlap(byte[] shape){
            if(shape==null||shape.Length!=PeerCall.Bands*PeerCall.Phases)return false;
            double background=PeerCall.Evidence(Ambient,shape);
            return Known.Any(p=>PeerCall.Evidence(p.Calls,shape)>=Math.Max(.60,background+.20));
        }
        internal double VoiceEvidence(PlumageMemory peer,byte[] voice){
            if(voice==null)return 0;
            double competitor=PeerCall.Evidence(Ambient,voice);
            foreach(var other in Known)if(other!=peer)competitor=Math.Max(competitor,PeerCall.Evidence(other.Calls,voice));
            return Math.Max(0,PeerCall.Evidence(peer.Calls,voice)-competitor);
        }
        struct PeerMatch
        {
            public PlumageMemory Peer;
            public double Colour,Sound;
            public double? Motion;

            double Cost(PeerTrack track,int shared){
                double distance=0;
                if(shared>=0)distance=shared==(Peer.MotionMask&track.MotionMask)?
                    Motion.Value:Peer.MotionDifference(track,shared);
                return Colour+.98*distance-.68*Sound;
            }
            public bool Beats(PeerMatch other,PeerTrack track){
                // Zero regional support still leaves three gross motion
                // measurements. Without a history even those are unknown.
                int shared=Motion.HasValue&&other.Motion.HasValue?
                    track.MotionMask&Peer.MotionMask&other.Peer.MotionMask:-1;
                return other.Cost(track,shared)-Cost(track,shared)>=.075;
            }
        }
        static bool Plausible(PlumageMemory peer,PeerTrack track,double[] pigment,double sound,out PeerMatch match){
            double colour=ParrotSight.Difference(peer.Colors,pigment);
            match=new PeerMatch{Peer=peer,Colour=colour,Sound=sound};
            if(colour>.36&&!(sound>.55&&colour<.52))return false;
            if(peer.MotionSamples>=3&&track.Samples>=3)match.Motion=peer.MotionDifference(track);
            return !(match.Motion>.32&&sound<.55);
        }
        internal PlumageMemory Identify(PeerTrack track,byte[] voice,ICollection<PlumageMemory> occupied,bool learnNew)
        {
            bool fragment=track.Sight.Fragment;
            if(track.Sight.Colors==null||fragment&&track.ConfirmedPeer==null)return null;
            var pigment=fragment||track.ConsistentColour?track.StablePigment:track.Sight.Colors;
            PeerMatch best=default(PeerMatch);int candidates=0;
            bool similarOccupied=false;
            // Only a unique strongest voice can exceed every competitor.
            // Measure each family once, including ties and the room baseline.
            PlumageMemory loudest=null;double high=0,rival=PeerCall.Evidence(Ambient,voice);
            if(voice!=null)foreach(var p in Known){
                double e=PeerCall.Evidence(p.Calls,voice);
                if(e>high){rival=Math.Max(rival,high);high=e;loudest=p;}
                else rival=Math.Max(rival,e);
            }
            // A missing region in a third profile cannot erase evidence
            // shared by the first two. A match must clear the same margin
            // against each rival using only their common measurements.
            double strongest=Math.Max(0,high-rival);
            foreach(var peer in Known){
                PeerMatch candidate;
                if(!Plausible(peer,track,pigment,peer==loudest?strongest:0,out candidate))continue;
                if(occupied.Contains(peer)){similarOccupied=true;continue;}
                candidates++;
                if(best.Peer==null||candidate.Beats(best,track))best=candidate;
            }
            // A fragment can only corroborate an unambiguous recent match.
            if(fragment&&best.Peer!=track.ConfirmedPeer)return null;
            if(best.Peer!=null){
                // Different pairs can share different regions, so leads
                // need not be transitive. Verify the survivor in linear time.
                if(candidates>1)foreach(var peer in Known){
                    if(peer==best.Peer||occupied.Contains(peer))continue;
                    PeerMatch candidate;
                    if(Plausible(peer,track,pigment,peer==loudest?strongest:0,out candidate)&&
                        !best.Beats(candidate,track))return null;
                }
                return best.Peer;
            }
            if(!learnNew||(similarOccupied&&track.Samples<5))return null;
            // Already confirmed observations from the legacy tracker can lack
            // source timestamps. New retinal tracks must first accumulate
            // several coherent measurements, never just a single passing patch.
            if(track.Sight.CapturedUtc!=DateTime.MinValue&&!track.ConsistentColour)return null;
            var learned=new PlumageMemory{Colors=(double[])pigment.Clone()};Known.Add(learned);return learned;
        }
        public bool Valid(){return Known!=null&&Known.All(p=>p!=null&&p.Valid())&&PeerCall.Valid(Ambient,true)&&Circuit!=null&&Circuit.Valid();}
    }
}
