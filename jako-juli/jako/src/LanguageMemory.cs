using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    internal enum Surrounding {Food,Water,Play,Arrival,OtherBird}
    public sealed class WordExperience
    {
        public string Key="";
        public Motif Voice=new Motif();
        public AttributeLinks Attributes=new AttributeLinks();
        internal VisualLinks Concepts {get{return Attributes.Concepts;}}
        public double[] Scenes=new double[LanguageMemory.Dimensions],Support=new double[LanguageMemory.Dimensions];
        public double[] Replies=new double[3];
        public double Bids;
        public uint Neighbors;
        public ReceptiveNeuron Receptive=new ReceptiveNeuron();
        public PairAssociation PairLink;
        public bool ShouldSerializeReceptive(){return Receptive.Trials[0]>0||Receptive.Excluded!=null;}
        public bool ShouldSerializeAttributes(){return Attributes.Mass>0||Concepts.Mass>0;}
        public bool ShouldSerializeScenes(){return Scenes.Any(v=>v!=0);}
        public bool ShouldSerializeSupport(){return Support.Any(v=>v!=0);}
        // Strength of delayed reactivation. Reading a trace never rehearses it.
        public double Consolidation;
        internal const double RepeatInterval=10;
        const double ExposureSpan=60;
        // Union of one-minute intervals anchored at accepted onsets. Only
        // the overlap is stored, so old counts retain their original support.
        // The minute is a simulation scale, not a biological threshold.
        public double HearingOverlapSeconds;
        public bool ShouldSerializeHearingOverlapSeconds(){return HearingOverlapSeconds!=0;}
        internal bool ValidOverlap(){
            return HearingOverlapSeconds>=0&&HearingOverlapSeconds<=(Voice.Heard-1.0)*(ExposureSpan-RepeatInterval);
        }
        internal double Exposure(){
            return Math.Max(1,Voice.Heard-HearingOverlapSeconds/ExposureSpan);
        }
        internal double Access(Bird bird,double at)
        {
            double age=Math.Max(0,at-LastEvidence);
            double support=1+Consolidation+Math.Log(1.0+Voice.Rewards)+Math.Log(Exposure())*.25;
            double relative=age/(14400*bird.Traits.Retention*support*support);
            return 1/Math.Sqrt(1+relative*relative);
        }
        internal void Reinstate(Bird bird,double at,double elapsed,double clarity)
        {
            if(Voice.Heard==0||elapsed<RepeatInterval)return;
            double spacing=1-Math.Exp(-elapsed/1800);
            double gain=spacing*Life.Unit(clarity)*(.3+.7*Access(bird,at))*bird.Traits.LearningRate;
            Consolidation+=gain/(1+Consolidation);
            // Use pre-event access above. Learn increments Heard exactly once
            // after this update. No credit for rejected or duplicate tokens.
            HearingOverlapSeconds+=Math.Max(0,ExposureSpan-elapsed);
        }
        internal double Use(Bird bird,double[] cues,LanguageMemory memory)
        {
            double descriptive=Math.Max(Fit(cues,memory),bird.Attention.Language.AttributeFit(bird,this,memory));
            double access=Access(bird,bird.ObservationTime);
            if(!bird.PersonSeen||Bids<2.6)return access*descriptive;
            double food=bird.Bowl.Sum()<.02?bird.Hunger:0,water=bird.WaterBowl<.02?bird.Thirst:0;
            double expected=Math.Max(food*Replies[0],Math.Max(water*Replies[1],bird.ExploreNeed*.55*Replies[2]));
            return access*Math.Max(descriptive,Life.Unit(expected/(Bids+1)));
        }
        public double Mass,LastEvidence=-100,Clarity;
        internal double Fit(double[] cues,LanguageMemory memory)
        {
            if(Mass<2.7)return 0;
            double best=0;
            for(int i=0;i<Math.Min(cues.Length,Scenes.Length);i++){
                if(cues[i]<=0)continue;
                double rate=Scenes[i]/(Mass+.65),rival=0;
                for(int j=0;j<Scenes.Length;j++)if(i!=j)rival=Math.Max(rival,Scenes[j]/(Mass+.65));
                double background=memory.Background[i]/(memory.Observations+1);
                // Common filler words and ambiguous co-occurrences have little contrast.
                double specificity=Math.Min(rate-.68*background,rate-.93*rival);
                double coverage=Life.Unit(Support[i]/(.85+(memory.CueExposure??memory.Background)[i]));
                best=Math.Max(best,cues[i]*Math.Max(0,specificity-.09)*Math.Sqrt(coverage));
            }
            uint shapes=Neighbors;int variety=0;
            while(shapes!=0&&variety<4){shapes&=shapes-1;variety++;}
            // The word and scene were observed even when its neighbours
            // were unclear. Use the single-phrase baseline without inventing
            // a phrase bit. Only distinct confirmed phrases add diversity.
            return Life.Unit(best*(.50+.50*Mass/(Mass+4))*(.86+.12*Math.Max(1,variety)));
        }
    }

    public sealed class LanguageMemory
    {
        internal const int ObjectStart=5,Dimensions=ObjectStart+80;
        internal const double ContextLoss=.02,ContextRetention=1-ContextLoss;
        public List<WordExperience> Entries=new List<WordExperience>();
        public AttributeLinks VisualBackground=new AttributeLinks();
        public VisualMap VisualCodes=new VisualMap();
        internal VisualLinks ContextFrequency {get{return VisualBackground.Concepts;}}
        public double[] Background=new double[Dimensions];
        public double[] CueExposure;
        public ReceptiveMemory ReceptivePool=new ReceptiveMemory();
        public PairEnvironment Pairs;
        public double Observations;
        static bool Range(double v,double max){return v>=0&&v<=max;}
        public bool Valid(double now)
        {
            if(Pairs!=null&&!Pairs.Valid()||ReceptivePool==null||!ReceptivePool.Valid()||VisualCodes==null||!VisualCodes.Valid()||VisualBackground==null||!VisualBackground.Valid()||
                ContextFrequency==null||!ContextFrequency.Valid(VisualCodes)||Entries==null||Background==null||Background.Length!=Dimensions||!Range(Observations,51)
                ||CueExposure!=null&&(CueExposure.Length!=Dimensions||CueExposure.Any(x=>!Range(x,50.00001)))
                ||Background.Any(x=>!Range(x,Observations+.00001)))return false;
            var ids=new HashSet<int>();var keys=new HashSet<string>();
            foreach(var word in Entries){
                if(word==null||word.Attributes==null||!word.Attributes.Valid()||word.Concepts==null||!word.Concepts.Valid(VisualCodes)||
                    word.Concepts.Exposure.Where((x,i)=>x>ContextFrequency.Exposure[i]+.000001).Any()||
                    word.Key==null||word.Key.Length!=24||!keys.Add(word.Key)||word.Scenes==null||word.Scenes.Length!=Dimensions
                    ||word.Replies==null||word.Replies.Length!=3||!Range(word.Bids,11)||word.Replies.Any(x=>!Range(x,word.Bids+.00001))
                    ||word.Support==null||word.Support.Length!=Dimensions||word.Support.Any(x=>!Range(x,Observations+.00001))
                    ||!Range(word.Mass,26)||word.Scenes.Any(x=>!Range(x,word.Mass+.00001))||!Range(word.Clarity,1)
                    ||!Range(word.Consolidation,Int32.MaxValue)||!Range(word.LastEvidence,now))return false;
                var m=word.Voice;
                if(m==null||word.PairLink!=null&&!word.PairLink.Valid(Pairs,m.Heard)||!word.ValidOverlap()||word.Receptive==null||!word.Receptive.Valid(ReceptivePool,m.Heard)||m.Number>=0||!ids.Add(m.Number)||!m.ValidResidual()||!WordVoice.ValidTemplate(m)
                    ||m.Heard<1||m.Attempts<0||m.Rewards<0||!Range(m.First,now)
                    ||!Range(m.Last,now)||!Range(m.Skill,1)||m.Trials==null||m.Trials.Count>32
                    ||m.Reinforcements==null||m.Reinforcements.Count>32)return false;
            }
            return SoloVision.Balanced(ReceptivePool.Solo,Entries);
        }
        readonly Dictionary<string,WordExperience> byKey=new Dictionary<string,WordExperience>(StringComparer.Ordinal);
        readonly Dictionary<int,Motif> byNumber=new Dictionary<int,Motif>();
        int nextNumber=-1;
        void IndexWords()
        {
            if(byKey.Count==Entries.Count)return;
            byKey.Clear();byNumber.Clear();nextNumber=-1;
            foreach(var word in Entries){
                byKey.Add(word.Key,word);byNumber.Add(word.Voice.Number,word.Voice);
                if(word.Voice.Number<=nextNumber&&word.Voice.Number>Int32.MinValue)nextNumber=word.Voice.Number-1;
            }
        }
        internal WordExperience Lookup(string key){
            IndexWords();WordExperience word;return byKey.TryGetValue(key,out word)?word:null;
        }
        WordExperience Remember(HeardWord token,double at)
        {
            while(byNumber.ContainsKey(nextNumber))nextNumber=nextNumber==Int32.MinValue?-1:nextNumber-1;
            int number=nextNumber;
            var word=new WordExperience{Key=token.Key,Voice=new Motif{Number=number,First=at,Template=token.Features,Envelope=token.Envelope}};
            Entries.Add(word);byKey.Add(word.Key,word);byNumber.Add(number,word.Voice);return word;
        }
        // Measure variation in neighbouring words, not the number of times
        // a recognizer emitted a word or a whole phrase inside one event.
        static int Period(string[] keys,int n,int[] prefix)
        {
            if(n<2)return n;
            for(int i=1;i<n;i++){
                int j=prefix[i-1];
                while(j>0&&keys[i]!=keys[j])j=prefix[j-1];
                if(keys[i]==keys[j])j++;
                prefix[i]=j;
            }
            int period=n-prefix[n-1];
            return n%period==0?period:n;
        }
        internal static uint ContextShape(IList<HeardWord> tokens)
        {
            var keys=new string[tokens.Count];var prefix=new int[keys.Length];
            for(int i=0;i<keys.Length;i++)keys[i]=tokens[i].Key;
            // Reduce before folding adjacent duplicates so ABA ABA retains
            // the shared boundary. Reduce again if stutters exposed a cycle.
            int limit=Period(keys,keys.Length,prefix),n=0;
            bool[] doubled=null;
            for(int i=0;i<limit;i++){
                if(n==0||keys[n-1]!=keys[i])keys[n++]=keys[i];
                else{
                    if(doubled==null)doubled=new bool[limit];
                    doubled[n-1]=true;
                }
            }
            if(doubled!=null){
                n=Period(keys,n,prefix);
                n=ClosedPhraseLength(keys,n,prefix,doubled);
            }
            uint shape=2166136261;
            for(int i=0;i<n;i++)foreach(char c in keys[i])shape=unchecked((shape^c)*16777619u);
            return shape;
        }
        static int ClosedPhraseLength(string[] keys,int n,int[] prefix,bool[] doubled){
            // If a phrase starts and ends with the same word, folding runs
            // merges the two copies at each join. Require an actual second
            // token there before treating the overlap as another full copy.
            if(n<5||keys[0]!=keys[n-1])return n;
            int body=n-1,unit=Period(keys,body,prefix);
            for(int span=unit;span<=body/2;span+=unit){
                if(body%span!=0)continue;
                int join=span;
                while(join<body&&doubled[join])join+=span;
                if(join==body)return span+1;
            }
            return n;
        }
        // Project already decoded episodes in the same order as Learn.
        // An older unfinished clip can delay commits but cannot turn a
        // repeated word into fresh evidence. Unrecognised audio supplies
        // no key. A repeat also cannot move the next eligible boundary.
        internal static double PendingEvidence(string key,SpeechEpisode prior,double previous,double now){
            if(prior.Tokens==null||!prior.Tokens.Any(t=>t.Key==key))return previous;
            double elapsed;double? clarity;
            double end=ObservationEnd(prior.Tokens.Where(t=>t.Key==key),prior.Clock,prior.At,
                now,previous,out elapsed,out clarity);
            return elapsed>=WordExperience.RepeatInterval?end:previous;
        }
        // Prefer a complete eligible occurrence over an end alone, then
        // the first eligible end within that tier, regardless of decoding order.
        // Keep rejected occurrences on the audio clock too, so a late batch
        // cannot turn an early repetition into another observation.
        static double ObservationEnd(IEnumerable<HeardWord> tokens,WordClock? clock,double received,
            double now,double previous,out double elapsed,out double? clarity){
            clarity=null;
            if(clock.HasValue){
                double earliest=double.PositiveInfinity,latest=double.NegativeInfinity;
                bool complete=false;
                foreach(var token in tokens){
                    double end=clock.Value.HearingEnd(token,now);
                    if(!(end>=0&&end<=now))continue;
                    latest=Math.Max(latest,end);
                    if(WordClock.Interval(end,previous)<WordExperience.RepeatInterval)continue;
                    bool timed=!double.IsNaN(token.Start);
                    if(complete&&!timed)continue;
                    if(timed&&!complete||end<earliest||end==earliest&&token.Confidence>clarity){
                        earliest=end;clarity=token.Confidence;complete=timed;
                    }
                }
                if(latest>=0){
                    double selected=earliest<=latest?earliest:latest;
                    elapsed=WordClock.Interval(selected,previous);
                    return selected;
                }
            }
            elapsed=received-previous;
            return received;
        }
        enum ViewMatch {Absent,Excluded,Independent}
        static ViewMatch MatchView(IEnumerable<HeardWord> tokens,WordClock clock,double previous,double now,
            ViewInterval[] views,double since=0){
            // Both conditions must hold for the same occurrence. An early
            // repetition still rules out a control, but a later sound outside
            // the view cannot turn it into independent visual evidence.
            var result=ViewMatch.Absent;
            foreach(var token in tokens){
                if(!clock.DuringView(token,since,now,views)){
                    if(result==ViewMatch.Absent&&clock.PossibleMention(token,now,views,since))
                        result=ViewMatch.Excluded;
                    continue;
                }
                if(result==ViewMatch.Absent)result=ViewMatch.Excluded;
                double end=clock.CoreEnd(token,now);
                if(end>=0&&end<=now&&WordClock.Interval(end,previous)>=WordExperience.RepeatInterval)
                    return ViewMatch.Independent;
            }
            return result;
        }
        static bool MissingMention(IList<HeardWord> tokens,WordClock? clock,double now,ViewInterval[] views,double since=0){
            double[] previous=null;
            foreach(var token in tokens){
                var ends=token.OmittedEnds;
                if(ends==null||ends==previous)continue;
                if(!clock.HasValue||clock.Value.CouldCoverGap(ends,now,views,since,token.OmittedStartSamples))return true;
                previous=ends;
            }
            return false;
        }
        // A comparison can survive a break in sight. A rival or an
        // undecoded sound only obscures the intervals it could overlap.
        // Individual forecasts still use the entire encounter once.
        sealed class PairMentions {
            readonly ViewInterval[][] intervals;
            readonly PairPrediction.Sources[] sources;
            readonly PairPrediction prediction;
            readonly double since;
            internal PairMentions(PairFrame pair,PairPrediction expected){
                prediction=expected;since=pair.Since;
                intervals=pair.Views==null||pair.Views.Length<=1?new[]{pair.Views}:
                    pair.Views.Select(view=>new[]{view}).ToArray();
                sources=new PairPrediction.Sources[intervals.Length];
                for(int i=0;i<sources.Length;i++)sources[i]=new PairPrediction.Sources();
            }
            internal ViewMatch Match(int number,IEnumerable<HeardWord> group,WordClock clock,double previous,double now,bool fresh){
                var best=ViewMatch.Absent;
                for(int i=0;i<intervals.Length;i++){
                    var match=MatchView(group,clock,previous,now,intervals[i],since);
                    if(match==ViewMatch.Absent)continue;
                    if(match>best)best=match;
                    // A possible overlap can mask a competitor, but
                    // cannot become a cue via a later, eligible repeat.
                    prediction.Include(sources[i],number,fresh&&match==ViewMatch.Independent);
                }
                return best;
            }
            internal PairPrediction.Sources Resolve(IList<HeardWord> tokens,WordClock clock,double now,bool gap){
                PairPrediction.Sources found=null;
                for(int i=0;i<sources.Length;i++){
                    if(!sources[i].Independent)continue;
                    if(gap&&MissingMention(tokens,clock,now,intervals[i],since))continue;
                    // Two different complete pairs cannot both explain
                    // the one outcome. Never select by order or accuracy.
                    if(found!=null&&!found.SamePair(sources[i]))return new PairPrediction.Sources();
                    found=sources[i];
                }
                return found??new PairPrediction.Sources();
            }
        }
        internal ReceptiveWindow Learn(Bird bird,IList<HeardWord> tokens,double[] scene,double at,string session,Person partner,VisualExample example=null,VisualField field=null,int sensors=0,PartnerInterval? overlap=null,ReceptiveWindow window=null,WordClock? clock=null,PairPrediction expected=null,PairFrame comparison=null,ViewInterval[] featureViews=null,
            LanguageScenes.Intake[] intake=null)
        {
            if(tokens.Count==0)return null;
            bool accepted=false;
            if(window==null)window=new ReceptiveWindow();
            bool sameCapture=false;
            var visibleField=field;
            if(example!=null&&example.Consumed)example=null;
            // A word can predict a later object without having been heard
            // alongside its features. Keep the broad context window intact.
            bool sampled=false;
            var mentions=clock.HasValue&&featureViews!=null?new ReceptiveWindow():window;
            var paired=clock.HasValue&&comparison!=null?new ReceptiveWindow():window;
            var witnesses=paired!=window&&expected!=null?new PairMentions(comparison,expected):null;
            // Within one utterance each type supplies at most one observation.
            foreach(var group in tokens.GroupBy(t=>t.Key)){
                var token=group.OrderByDescending(t=>t.Confidence).First();
                var word=Lookup(token.Key);
                double previous=word==null?-WordExperience.RepeatInterval:word.LastEvidence;
                double elapsed;double? clarity;
                double heardAt=ObservationEnd(group,clock,at,bird.ObservationTime,previous,out elapsed,out clarity);
                if(word==null)word=Remember(token,heardAt);
                // The clearest token need not be the one seen with the person.
                // Count at most one association, even across many repetitions.
                if(partner!=null){
                    if(clock.HasValue&&overlap.HasValue){
                        // Only repeats fully inside the confirmed track count.
                        // The first can strengthen the link. The last starts
                        // the gap to the next independent encounter.
                        double first=double.PositiveInfinity,last=double.NegativeInfinity;
                        foreach(var heard in group){
                            if(!overlap.Value.Covers(heard))continue;
                            double end=clock.Value.EndOf(heard);
                            if(!(end>=0&&end<=bird.ObservationTime))continue;
                            first=Math.Min(first,end);last=Math.Max(last,end);
                        }
                        if(first<=last)SocialLearning.Hear(bird,partner,word.Voice,first,last);
                    }else if(!overlap.HasValue||group.Any(overlap.Value.Covers))
                        SocialLearning.Hear(bird,partner,word.Voice,at);
                }
                bool fresh=elapsed>=WordExperience.RepeatInterval;
                bool simultaneous=true;
                if(mentions!=window){
                    var match=MatchView(group,clock.Value,previous,bird.ObservationTime,featureViews);
                    simultaneous=fresh&&match==ViewMatch.Independent;
                    if(match!=ViewMatch.Absent)(simultaneous?mentions.Active:mentions.Repeated).Add(word);
                }
                if(paired!=window){
                    // A word from before the pair appeared provides neither
                    // a match nor a counterexample for that comparison.
                    var match=witnesses==null?MatchView(group,clock.Value,previous,bird.ObservationTime,
                        comparison.Views,comparison.Since):
                        witnesses.Match(word.Voice.Number,group,clock.Value,previous,bird.ObservationTime,fresh);
                    (fresh&&match==ViewMatch.Independent?paired.Active:paired.Repeated).Add(word);
                }
                if(!fresh){
                    if(heardAt<=word.LastEvidence)sameCapture=true;
                    window.Repeated.Add(word);continue;
                }
                window.Active.Add(word);
                if(simultaneous&&!sampled){
                    if(field!=null&&!field.Consume())field=null;
                    if(field!=null)ContextFrequency.Observe(field);
                    if(example!=null){VisualBackground.Observe(example,false);example.Consumed=true;}
                    sampled=true;
                }
                if(!accepted){
                    if(CueExposure==null)CueExposure=(double[])Background.Clone();
                    Observations=Observations*ContextRetention+1;
                    for(int k=0;k<Dimensions;k++){
                        Background[k]=ContextRetention*Background[k]+scene[k];
                        // Only evidence about this cue can compete for its associations.
                        if(scene[k]<=0)continue;
                        double retain=1-ContextLoss*scene[k];
                        CueExposure[k]=retain*CueExposure[k]+scene[k];
                        foreach(var stored in Entries)stored.Support[k]*=retain;
                    }
                    accepted=true;
                }
                var voice=word.Voice;
                word.Reinstate(bird,heardAt,elapsed,clarity??token.Confidence);
                if(simultaneous&&example!=null)word.Attributes.Observe(example);
                // A second appearance of the same word is not a control
                // observation for itself, even in a multi-word utterance.
                if(simultaneous&&field!=null)word.Concepts.Observe(field,
                    field.History==null?null:field.History.Comparison(at,voice.Number,field),ContextFrequency,VisualCodes,voice.Number,at);
                if(token.Confidence>word.Clarity){
                    voice.Template=token.Features;voice.TemplateResidual=null;voice.PeriodResidual=null;
                    voice.Envelope=token.Envelope;word.Clarity=token.Confidence;
                }
                voice.Heard++;voice.Last=heardAt;
                if(voice.Session!=session){voice.Sessions++;voice.Session=session;}
                word.Mass=.96*word.Mass+1;
                for(int k=0;k<Dimensions;k++){
                    // Keep the shared scene for background and receptive predictions.
                    // Only the word's own association needs the distance to the bite.
                    double evidence=scene[k];
                    if(intake!=null&&k<intake.Length&&intake[k]!=null&&clock.HasValue)
                        evidence=intake[k].Evidence(group,clock.Value,previous,at,evidence);
                    word.Scenes[k]=.96*word.Scenes[k]+evidence;word.Support[k]+=evidence;
                }
                word.LastEvidence=heardAt;
            }
            // All groups must read the same preceding field. Even a repeated
            // word disqualifies this scene as a future control for that word.
            if(visibleField!=null&&visibleField.History!=null)
                visibleField.History.Record(visibleField,at,mentions,sampled&&field!=null,
                    MissingMention(tokens,clock,bird.ObservationTime,featureViews));
            // A second decoding of the same capture is not a new exposure.
            // In a later utterance only the repeated tokens are ineligible.
            if(sameCapture||window.Active.Count==0)return null;
            if(comparison!=null&&paired.Active.Count>0&&comparison.Consume()){
                if(Pairs==null)Pairs=new PairEnvironment();
                // A comparison can start later than the wider feature view.
                // Use exactly the intervals that qualified the retained words.
                bool gap=MissingMention(tokens,clock,bird.ObservationTime,comparison.Views,comparison.Since);
                var joint=witnesses==null?null:witnesses.Resolve(tokens,clock.Value,bird.ObservationTime,gap);
                Pairs.Observe(comparison.Observation,paired,expected,gap,joint);
            }
            window.Session=session;window.At=at;
            if(window.Series<0)window.Series=bird.Attention.Language.CameraSeries;
            window.RecordSequence(this,tokens,clock,bird.ObservationTime);
            // A dropped row can make the same phrase look shorter each
            // time. Keep the audible words and their sensory evidence, but
            // credit a new phrase only with the same order evidence used
            // for receptive comparisons. Preserve complete untimed lists.
            bool untimed=!clock.HasValue&&tokens.All(t=>double.IsNaN(t.Start)&&double.IsNaN(t.End)&&!t.CoreEndSample.HasValue);
            if(!window.Incomplete&&(window.Sequence!=null||untimed)){
                uint context=1u<<(int)(ContextShape(tokens)>>27);
                foreach(var word in window.Active)word.Neighbors|=context;
            }
            ReceptivePool.Observe(window,scene,ReceptiveMemory.Events|sensors);
            return window;
        }
        internal bool Ready(Bird bird){return Entries.Any(w=>w.Voice.Ready(bird.Time));}
        internal Motif Find(int number){IndexWords();Motif voice;return byNumber.TryGetValue(number,out voice)?voice:null;}
        internal double Opportunity(Bird bird)
        {
            if(Entries.Count==0||bird.Time-bird.LastPractice<60)return 0;
            var cues=bird.Attention.Language.SpeakingContext(bird);
            double best=0;
            foreach(var word in Entries)if(word.Voice.Ready(bird.Time))best=Math.Max(best,word.Use(bird,cues,this));
            return best;
        }
        internal Motif Choose(Bird bird,bool hasOtherSounds,bool calling)
        {
            if(Entries.Count==0||bird.Time-bird.LastPractice<60)return null;
            var cues=bird.Attention.Language.SpeakingContext(bird);
            int ordinary=Entries.Count;
            var vocal=new MotorPool(ordinary+1);vocal.Open(bird.Time);
            if(calling||hasOtherSounds)vocal.Enable(ordinary);
            for(int i=0;i<Entries.Count;i++){
                var word=Entries[i];
                if(!word.Voice.Ready(bird.Time))continue;
                vocal.Enable(i);
                double fit=word.Use(bird,cues,this);
                vocal.Project(i,fit);
                vocal.Project(i,SocialLearning.Affinity(bird,word.Voice.Number),fit);
                vocal.Project(i,1-word.Access(bird,bird.ObservationTime),-1);
                if(calling)vocal.Project(i,1-fit,-1);
            }
            int fired=vocal.Recruit(bird);
            return fired>=0&&fired<ordinary?Entries[fired].Voice:null;
        }
    }

    // A trial can outlive speech decoding. Keep the cue vector and references
    // to active and excluded words, never the utterance, speaker or camera frames.
    internal sealed class CameraTrial
    {
        internal double End,Through;
        internal bool Frozen,Incomplete;
        internal double[] Scene;
        // Class indices only. A confirming pair supersedes isolated sightings.
        internal readonly HashSet<int> Unconfirmed=new HashSet<int>();
        internal ReceptiveWindow Words;
    }

    internal sealed class SpeechEpisode
    {
        public bool RecallEligible;
        internal double SoundEnd=double.NaN;
        internal int RecallSession;
        public int Sensors;
        public double At;
        public long Order;
        public double[] Scene;
        internal LanguageScenes.Intake[] Intake;
        internal CameraTrial Camera;
        internal int OpeningSeries;
        // Only during the camera delivery allowance, for an already
        // qualified word. RoomItem contains measurements, never pixels.
        internal RoomItem InterruptedSurface,InterruptedCompanion;
        internal bool BothWithdrawn;
        // Last uninterrupted, identical pre-word measurement. The original
        // field keeps its own capture time and acoustic eligibility.
        internal double? MatchedThrough;
        public VisualExample Example;
        internal VisualField Field;
        internal ViewInterval[] FeatureViews;
        internal PairPrediction PairExpectation;
        internal PairFrame Comparison;
        public List<HeardWord> Tokens;
        public string Session;
        public Person Partner;
        internal PartnerInterval? Overlap;
        internal WordClock? Clock;
        public Place Station;
    }

    internal sealed class LanguageScenes
    {
        internal const double Window=6;
        internal const double SightLifetime=3,DeliveryLimit=2.5;
        const double OutcomeWindow=8;
        internal readonly SightForecast LaterObjects=new SightForecast();
        static double CameraWeight(double at,double from){
            double age=at-from;
            if(age<=Window)return Weight(age);
            return age<=Window+VisualClock.CaptureSlackLimit&&VisualClock.By(at,from+Window)?Weight(Window):0;
        }
        readonly Queue<CameraTrial> settling=new Queue<CameraTrial>();
        // A frame captured before the word can finish processing afterwards.
        // Rebuild only the trial's opening class evidence from the last such
        // frame. A recent memory can stay in Scene without being in that frame.
        // Never reopen a broken trial or resample the word's visual features.
        void OpeningFrame(SpeechEpisode item,double now,RoomItem[] report=null,double previous=double.NaN){
            var delayed=report!=null&&report.Length==1?report[0]:null;
            if(now<item.At||item.OpeningSeries!=CameraSeries||lastCapture<seriesStart||
                !VisualClock.By(lastCapture,item.At)||!VisualClock.By(item.At,lastCapture+SightLifetime))return;
            var trial=item.Camera;
            if(trial==null){
                trial=item.Camera=new CameraTrial{End=item.At+Window,Through=lastCapture,Scene=new double[last.Length]};
            }else{
                if(trial.Frozen||trial.Scene==null)return;
                Array.Clear(trial.Scene,0,trial.Scene.Length);
            }
            // A newer accepted pre-word capture can replace an uncertain
            // opening. A turn alone can only withdraw evidence. Never turn
            // a missing track into an observation of an empty opening.
            trial.Incomplete=openingIncomplete||views.Count==0;
            trial.Unconfirmed.Clear();
            if(views.Count!=0)foreach(int kind in views.Last().Kinds()){
                if(tracks.ContainsKey(kind))continue;
                var run=withdrawn[kind];
                // An opening before the interruption can use its historical
                // class evidence. After the interruption only recency remains.
                if(run.Last!=lastCapture||VisualClock.By(run.Lost,item.At)){
                    trial.Incomplete=true;continue;
                }
                int cue=LanguageMemory.ObjectStart+kind;
                if(!run.Confirmed){trial.Unconfirmed.Add(cue);continue;}
                trial.Scene[cue]=1;
                item.Scene[cue]=Math.Max(item.Scene[cue],VisibleWeight(item.At,run.First));
            }
            foreach(var pair in tracks){
                int cue=LanguageMemory.ObjectStart+pair.Key;
                if(pair.Value.Confirmed)trial.Scene[cue]=1;
                else trial.Unconfirmed.Add(cue);
            }
            // A delayed pre-word frame may contradict a previously stable
            // view. It may withdraw that evidence, never supply a new example.
            if(partialWordField||trial.Incomplete){
                // If this single surface was lost AFTER the word, a matching
                // pre-word capture can leave the original evidence intact.
                // Never grant a new sample or extend its acoustic interval.
                if(!trial.Incomplete&&(UnchangedOpening(item,delayed)||UnchangedPair(item,report)))return;
                item.InterruptedSurface=item.InterruptedCompanion=null;
                item.Example=null;item.Field=null;item.Comparison=null;item.FeatureViews=null;
                return;
            }
            if(item.Comparison!=null&&!item.Comparison.SameEncounter(PairAt(item.At,now)))item.Comparison=null;
            if(item.Field!=null){
                if(!Current(item.Field,item.At,now))item.Field=null;
                else if(item.Field.HueOptions!=null)foreach(var track in tracks)
                    item.Field.CheckOptions(track.Key,track.Value.HueOptions);
            }
            // An identical correction may itself be followed by a later
            // pre-word report. Keep a separate watermark, never re-date the
            // original comparison or bridge an intervening mismatch.
            if(item.Comparison!=null&&item.Field!=null&&item.Field.Items.Count==2&&
                (item.MatchedThrough??item.Field.Captured)==previous&&
                SamePairReport(report))item.MatchedThrough=lastCapture;
            if(item.Example!=null){
                Track track;
                if(contestedExample||tracks.Count!=1||!tracks.TryGetValue(item.Example.Kind,out track)||
                    track.Example==null||track.Example!=item.Example&&!track.Example.Refines(item.Example)||
                    !Appearance.Consistent(item.Example.Activity,track.Stable))item.Example=null;
                else if(item.Field!=null&&(item.MatchedThrough??item.Field.Captured)==previous&&
                    SameSurface(track.Previous,delayed))item.MatchedThrough=lastCapture;
            }
        }
        bool SamePairReport(RoomItem[] report){
            if(report==null||report.Length!=2||tracks.Count!=2||
                report[0].Class==report[1].Class)return false;
            foreach(var item in report){
                Track track;
                if(!tracks.TryGetValue(item.Class,out track)||track.Last!=lastCapture||
                    !SameSurface(track.Previous,item))return false;
            }
            return true;
        }
        // A missing second member must never turn a comparison into
        // a single-object example. Check both class-labelled surfaces and
        // the original interruption without sampling either a second time.
        bool UnchangedPair(SpeechEpisode word,RoomItem[] report){
            var a=word.InterruptedSurface;var b=word.InterruptedCompanion;
            if(a==null||b==null||report==null||report.Length!=2||contestedExample||
                word.Comparison==null||word.Field==null||word.Example!=null)return false;
            var prior=withdrawn[a.Class];
            if(!prior.Confirmed||prior.Last!=lastCapture||VisualClock.By(prior.Lost,word.At))return false;
            Track remaining=null;
            if(tracks.Count==0){
                var priorB=withdrawn[b.Class];
                if(!word.BothWithdrawn||!priorB.Confirmed||priorB.Last!=lastCapture||
                    VisualClock.By(priorB.Lost,word.At))return false;
            }else if(tracks.Count!=1||!tracks.TryGetValue(b.Class,out remaining)||!remaining.Confirmed||
                remaining.Last!=lastCapture||remaining.ConfirmedAt>word.At||remaining.Previous!=b)return false;
            int first=report[0].Class==a.Class?0:1;
            if(!SameSurface(a,report[first])||!SameSurface(b,report[1-first]))return false;
            // See replaced the surviving track's descriptor. Only follow
            // that exact replacement across an otherwise uninterrupted view.
            // Keep the original field, comparison and word time unchanged.
            if(remaining!=null)word.InterruptedCompanion=remaining.Item;
            return true;
        }
        bool UnchangedOpening(SpeechEpisode item,RoomItem delayed){
            var original=item.InterruptedSurface;
            if(original==null||delayed==null||original.Class!=delayed.Class||tracks.Count!=0||
                contestedExample||item.Example==null||item.Field==null||item.Comparison!=null)return false;
            var run=withdrawn[original.Class];
            return run.Confirmed&&run.Last==lastCapture&&!VisualClock.By(run.Lost,item.At)&&
                SameSurface(original,delayed);
        }
        static bool SameSurface(RoomItem original,RoomItem delayed){
            return original!=null&&delayed!=null&&original.Class==delayed.Class&&
                original.Contour!=null&&original.Attributes!=null&&
                !original.AppearanceDeferred&&!original.FieldHasUnresolvedObjects&&
                !delayed.AppearanceDeferred&&!delayed.FieldHasUnresolvedObjects&&
                original.Bounds==delayed.Bounds&&SameFootprint(original,delayed)&&
                original.ContourSupport==delayed.ContourSupport&&delayed.Contour!=null&&
                delayed.Attributes!=null&&original.Contour.SequenceEqual(delayed.Contour)&&
                original.Attributes.SequenceEqual(delayed.Attributes);
        }
        // A positive sighting can arrive after the spoken words have been
        // learned. Keep only the scene weights and accepted word references
        // for the remaining delivery interval, never the recording or tokens.
        sealed class RecentContext {
            internal double At;
            internal double[] Scene;
            internal List<WordExperience> Words;
        }
        readonly List<RecentContext> recentContexts=new List<RecentContext>();
        void EndContexts(double now){
            foreach(var item in pending)
                if(item.InterruptedSurface!=null&&(now>=item.At+DeliveryLimit||lastCapture>=item.At))
                    item.InterruptedSurface=item.InterruptedCompanion=null;
            if(recentContexts.Count==0)return;
            recentContexts.RemoveAll(c=>lastCapture>=c.At+Window||now>=c.At+Window+DeliveryLimit||now<c.At);
        }
        void ConfirmContext(Bird bird,int kind,double captured){
            int k=LanguageMemory.ObjectStart+kind;last[k]=captured;
            foreach(var sample in pending){
                // Decoder latency must not let a new visual series
                // add an object to a word from the previous series.
                if(sample.OpeningSeries!=CameraSeries)continue;
                double value=CameraWeight(Math.Max(captured,sample.At),Math.Min(captured,sample.At));
                sample.Scene[k]=Math.Max(sample.Scene[k],value);
            }
            LateObject(bird.Mind.Language,k,captured);
            // Only a trial advanced by this exact capture can use its confirmation.
            foreach(var trial in CameraTrials())
                if(trial.Scene!=null&&trial.Through==captured){
                    trial.Scene[k]=1;trial.Unconfirmed.Remove(k);
                }
        }
        void PendingClass(int kind,double captured){
            int cue=LanguageMemory.ObjectStart+kind;
            foreach(var trial in CameraTrials())
                if(trial.Scene!=null&&trial.Through==captured&&trial.Scene[cue]==0)trial.Unconfirmed.Add(cue);
        }
        void LateObject(LanguageMemory memory,int cue,double captured){
            const double loss=LanguageMemory.ContextLoss;
            for(int i=0;i<recentContexts.Count;i++){
                var item=recentContexts[i];
                double value=CameraWeight(captured,item.At),old=item.Scene[cue];
                if(value<=old)continue;
                double delta=value-old;
                // An observation v updates support as (1-.02*v)*S + v*I.
                // Replacing old by value rescales the existing state. Restore
                // later words' own additions in reverse chronological order
                // so that only the earlier evidence undergoes the extra decay.
                double add=delta/(1-loss*old),keep=1-loss*add;
                memory.CueExposure[cue]=keep*memory.CueExposure[cue]+add;
                foreach(var word in memory.Entries)word.Support[cue]*=keep;
                double background=delta;
                for(int j=recentContexts.Count-1;j>i;j--){
                    var later=recentContexts[j];double restore=loss*later.Scene[cue]*add;
                    if(restore>0)foreach(var word in later.Words)word.Support[cue]+=restore;
                    add-=restore;background*=LanguageMemory.ContextRetention;
                }
                memory.Background[cue]+=background;
                // A word cannot have another accepted exposure within the
                // 2.5 s delivery interval (its repeat interval is 10 s).
                foreach(var word in item.Words){
                    word.Scenes[cue]+=delta;word.Support[cue]+=add;
                }
                item.Scene[cue]=value;
            }
        }
        IEnumerable<CameraTrial> CameraTrials(){
            foreach(var trial in settling)yield return trial;
            foreach(var item in pending)if(item.Camera!=null)yield return item.Camera;
        }
        void SettleCamera(Bird bird){
            while(settling.Count>0){
                var trial=settling.Peek();
                // The capture watermark is monotonic. Otherwise wait until
                // even a capture at End would exceed the delivery limit.
                if(trial.Scene!=null&&!trial.Frozen&&lastCapture<trial.End&&
                    bird.ObservationTime<trial.End+DeliveryLimit)break;
                settling.Dequeue();
                if(trial.Scene!=null&&!trial.Incomplete&&VisualClock.By(trial.End,trial.Through+SightLifetime))
                    bird.Mind.Language.ReceptivePool.Observe(trial.Words,trial.Scene,ReceptiveMemory.Camera,trial.Unconfirmed);
            }
        }
        // A detector class can contain two separately located surfaces.
        // Keep only their current feature evidence, not a second training
        // ticket. The comparison window can end while both remain visible.
        sealed class MemberView {
            public RoomItem Anchor;
            public GlanceEvidence Glance;
            public double[] Evidence;
            public double Match(int hue,int form){
                return Evidence==null?0:Math.Min(Evidence[hue],Evidence[form]);
            }
        }
        sealed class Track {
            public RoomItem Item,Previous;
            public MemberView[] Members;
            public double First,Last,Available,DetailFrom,TwinsFrom;
            public bool Confirmed,AwaitingSample;
            public MotionForecast Motion;
            public PendingTurn Turn;
            public double ConfirmedAt;
            public double[] Stable,Code;
            public uint HueOptions,EstablishedHues;
            public VisualExample Example;
            public PairSource Source;
            public RoomItem Anchor;
            public double StillSince;
            public RoomItem PatchAnchor;
            public double PatchSince;
            public GlanceEvidence Glance;
            public double? OutcomeThrough;
            public CueTrial Neural;
            public bool Visible(double at){return Confirmed&&at>=Available&&VisualClock.By(at,Last+SightLifetime);}
        }
        readonly Dictionary<int,Track> tracks=new Dictionary<int,Track>();
        // A class can stay in sight while the evidence for a particular
        // comparison disappears. Store only membership and separation at
        // accepted camera times, never pixels, labels from speech or poses.
        struct ViewStamp {
            internal double At;
            internal ulong Low,High,TwinLow,TwinHigh;
            internal int Pair;
            internal bool Incomplete;
            internal void Add(int kind,bool twin){
                // Class presence survives the loss of one member. A field
                // for a timed word must also agree on which classes had two.
                if(kind<64){
                    Low|=1UL<<kind;
                    if(twin)TwinLow|=1UL<<kind;
                }else{
                    High|=1UL<<(kind-64);
                    if(twin)TwinHigh|=1UL<<(kind-64);
                }
            }
            internal bool SameField(ViewStamp other){
                return Low==other.Low&&High==other.High&&TwinLow==other.TwinLow&&TwinHigh==other.TwinHigh;
            }
            internal IEnumerable<int> Kinds(){
                for(int k=1;k<LanguageMemory.Dimensions-LanguageMemory.ObjectStart;k++)
                    if(((k<64?Low:High)&(1UL<<(k%64)))!=0)yield return k;
            }
        }
        readonly Queue<ViewStamp> views=new Queue<ViewStamp>();
        void RecordView(double captured,bool incomplete,ViewStamp stamp){
            stamp.At=captured;stamp.Incomplete=incomplete;
            // Exclude already seen classes from future appearances even
            // when a missing twin prevents an exact object comparison.
            foreach(var entry in tracks)stamp.Add(entry.Key,entry.Value.Item.Twins!=null);
            if(!incomplete){
                RoomItem a=null,b=null;
                int count=0;
                foreach(var track in tracks.Values){
                    if(!VisualClock.By(captured,track.StillSince+OutcomeWindow))continue;
                    if(count==0)a=track.Item;
                    else if(count==1)b=track.Item;
                    count++;
                }
                if(count==1&&a.Twins!=null)stamp.Pair=PairObservation.ClassKey(a.Class,a.Class);
                if(count==2&&a.Twins==null&&b.Twins==null&&!a.Bounds.IntersectsWith(b.Bounds))
                    stamp.Pair=PairObservation.ClassKey(a.Class,b.Class);
            }
            while(views.Count>0&&!VisualClock.By(captured,views.Peek().At+OutcomeWindow))views.Dequeue();
            views.Enqueue(stamp);
        }
        ViewInterval[] EligibleViews(double since,int pair=0){
            var field=new ViewStamp();
            if(pair==0)foreach(var entry in tracks)field.Add(entry.Key,entry.Value.Item.Twins!=null);
            var eligible=new List<ViewInterval>();
            double from=0;int samples=0;
            foreach(var stamp in views){
                if(stamp.At<since)continue;
                bool same=!stamp.Incomplete&&(pair!=0?stamp.Pair==pair:stamp.SameField(field));
                if(same){
                    if(samples++==0)from=stamp.At;
                    continue;
                }
                if(samples>=2)eligible.Add(new ViewInterval{From=from,Until=stamp.At});
                samples=0;
            }
            // Confirm both sides of any interruption independently. The
            // earlier clear interval remains available to words heard then.
            if(samples>=2)eligible.Add(new ViewInterval{From=from,Until=double.PositiveInfinity});
            return eligible.ToArray();
        }
        internal readonly CoveredObjects Covered=new CoveredObjects();
        // Retain two numerical descriptors only when a clear turn removes
        // one or both members of a pair already qualified at speech onset.
        void RetainPairAtTurn(Track lost,SpatialFrame frame,double now){
            Track other=null;
            foreach(var t in tracks.Values)if(t!=lost)other=t;
            if(other==null)return;
            var second=EyeRoom.VisiblePart(frame,other.Item);
            if((second!=null&&second!=other.Item)||
                lost.Item.Twins!=null||other.Item.Twins!=null||
                lost.Item.Bounds.IntersectsWith(other.Item.Bounds))return;
            foreach(var word in pending){
                if(word.OpeningSeries!=CameraSeries||word.At<=lastCapture||
                    VisualClock.By(now,word.At)||now>=word.At+DeliveryLimit||
                    word.Field==null||(word.MatchedThrough??word.Field.Captured)!=lastCapture||word.Field.Items.Count!=2||
                    word.Comparison==null||word.Example!=null||
                    !CareReading.Recent(frame.At,lastFrame,SightLifetime+(now-word.At))||
                    !word.Comparison.SameEncounter(PairAt(word.At,
                        Math.Max(word.At,Math.Max(lost.Available,other.Available)))))continue;
                word.InterruptedSurface=lost.Item;
                word.InterruptedCompanion=other.Item;
                word.BothWithdrawn=second==null;
            }
        }
        // Read only the already confirmed camera tracks. In particular, never
        // call SelectObject or advance an exposure from an observer window.
        internal void RestrictSight(SpatialFrame frame,Bird bird){
            if(frame!=null&&!frame.Current(frame.At))frame=null;
            if(frame!=null&&frame.RoomWidth>0&&frame.RoomHeight>0){
                if(roomWidth>0&&(frame.RoomWidth!=roomWidth||frame.RoomHeight!=roomHeight)){
                    ResetCameraEvidence(bird.ObservationTime);
                    firstGridCapture=frame.CameraAt;
                }
                roomWidth=frame.RoomWidth;roomHeight=frame.RoomHeight;
            }
            if(bird.Paused||bird.Action==Act.Uyuyor)Covered.Clear();
            else Covered.View(frame);
            LaterObjects.Restrict(frame,bird.ObservationTime);
            if(tracks.Count==0)return;
            List<int> lost=null;
            foreach(var pair in tracks){
                var track=pair.Value;
                var visible=EyeRoom.VisiblePart(frame,track.Item);
                if(visible==track.Item)continue;
                if(visible==null)LaterObjects.Withdraw(pair.Key,bird.ObservationTime);
                // The turn removed evidence between captures. The first
                // clear view afterwards cannot pair with the pre-turn view.
                bool clear=!partialWordField&&!contestedExample;
                if(clear&&visible==null&&tracks.Count==2&&frame!=null&&
                    !bird.Paused&&bird.Action!=Act.Uyuyor&&pending.Count>0)
                    RetainPairAtTurn(track,frame,bird.ObservationTime);
                clear=clear&&tracks.Count==1;
                missingMember=partialWordField=true;
                lastWithdrawal=bird.ObservationTime;
                bool fresh=frame!=null&&track.Visible(bird.ObservationTime)&&
                    CareReading.Recent(frame.At,lastFrame,SightLifetime)&&!bird.Paused&&bird.Action!=Act.Uyuyor;
                if(fresh&&track.Previous!=null)
                    Covered.ObserveCover(track.Previous,track.Item,frame,bird.Mind.Vision.Continuity);
                viewIdentity=null;
                if(visible==null||!fresh){
                    if(visible!=null)LaterObjects.RetainBounds(pair.Key,visible);
                    if(lost==null)lost=new List<int>();
                    lost.Add(pair.Key);
                    // The second object may expire after speech began.
                    // Only close an existing comparison. Check both clocks
                    // at onset without extending the life of either track.
                    if(tracks.Count==1&&visible==null&&frame!=null&&!bird.Paused&&bird.Action!=Act.Uyuyor)
                        foreach(var word in pending)
                            if(word.InterruptedCompanion==track.Item&&word.OpeningSeries==CameraSeries&&
                                word.Comparison!=null&&track.Confirmed&&track.ConfirmedAt<=word.At&&
                                !VisualClock.By(bird.ObservationTime,word.At)&&bird.ObservationTime<word.At+DeliveryLimit&&
                                VisualClock.By(word.At,track.Last+SightLifetime)&&
                                CareReading.Recent(frame.At,lastFrame,SightLifetime+(bird.ObservationTime-word.At)))
                                word.BothWithdrawn=true;
                    // The view can expire after the word, before the turn.
                    // Check both clocks at onset only for the existing ticket.
                    // Cover, attention and the current view still require fresh input.
                    if(clear&&frame!=null&&!bird.Paused&&bird.Action!=Act.Uyuyor&&
                        visible==null&&track.Item.Twins==null&&!track.Item.Clipped&&
                        !track.Item.AppearanceDeferred&&!track.Item.FieldHasUnresolvedObjects&&
                        track.Item.Attributes!=null&&track.Item.Contour!=null)
                        foreach(var word in pending)
                            if(word.OpeningSeries==CameraSeries&&word.At>lastCapture&&
                                !VisualClock.By(bird.ObservationTime,word.At)&&bird.ObservationTime<word.At+DeliveryLimit&&
                                word.Example!=null&&word.Example==track.Example&&word.Field!=null&&
                                (word.MatchedThrough??word.Field.Captured)==lastCapture&&
                                track.ConfirmedAt<=word.At&&VisualClock.By(word.At,track.Last+SightLifetime)&&
                                CareReading.Recent(frame.At,lastFrame,SightLifetime+(bird.ObservationTime-word.At))&&
                                word.Field.Items.Count==1&&word.Comparison==null)
                                word.InterruptedSurface=track.Item;
                    withdrawn[pair.Key]=new PriorRun{Lost=bird.ObservationTime,First=track.First,
                        Last=track.Last,Confirmed=track.Confirmed};
                    continue;
                }
                // A new gaze can withdraw one member. It cannot grant an
                // encounter, extend the capture lifetime or confirm a feature.
                track.Previous=track.Previous==null?null:CoveredObjects.PriorMember(track.Previous,track.Item,visible);
                track.Turn=null;
                track.Item=track.Anchor=visible;track.StillSince=track.Last;
                track.Glance=new GlanceEvidence();
                track.Stable=track.Code=null;track.Example=null;track.Source=null;track.Members=null;
            }
            if(lost!=null)foreach(int key in lost)tracks.Remove(key);
        }
        internal DateTime LastObjectFrame {get{return lastFrame;}}
        internal int[] VisibleKinds(double now){
            return tracks.Values.Where(t=>t.Visible(now)).Select(t=>t.Item.Class).OrderBy(i=>i).ToArray();
        }
        int namedObject=-1,lookAt=-1;
        double nextLook;
        DateTime lastFrame=DateTime.MinValue;
        DateTime firstGridCapture=DateTime.MinValue;
        int roomWidth,roomHeight;
        TimeSpan? lastCameraTime;
        bool lastFieldUnresolved,contestedExample,openingIncomplete;
        // Unique referents require two complete views. A local object or
        // class can remain valid when another member has disappeared.
        bool missingMember,partialWordField;
        double lastWithdrawal=Double.NegativeInfinity;
        // A whole track has a different boundary from the loss of one
        // member of a pair. Keep it per class until a new series begins.
        // A second view can still be in the decoder. Keep only the old
        // run's times and confirmation state. Never recreate a live track.
        struct PriorRun {
            internal double Lost,First,Last;
            internal bool Confirmed;
            internal void Accept(double previous,double at){
                if(Last!=previous||!VisualClock.By(at,Last+SightLifetime)){
                    First=at;Confirmed=false;
                }else Confirmed=true;
                Last=at;
            }
        }
        readonly PriorRun[] withdrawn=new PriorRun[LanguageMemory.Dimensions-LanguageMemory.ObjectStart];
        double lastCapture=Double.NegativeInfinity;
        double lastVisualOutcome=Double.NegativeInfinity;
        double seriesStart=Double.PositiveInfinity;
        VisualHistory comparisons=new VisualHistory();
        object viewIdentity;
        internal int CameraSeries {get;private set;}
        internal void NewCameraSeries(double now){
            roomWidth=roomHeight=0;firstGridCapture=DateTime.MinValue;lastCameraTime=null;
            foreach(var item in pending)item.RecallEligible=false;
            ResetCameraEvidence(now);
        }
        void ResetCameraEvidence(double now){
            LaterObjects.Interrupt();
            Covered.Clear();views.Clear();
            CameraSeries++;
            foreach(var word in pending)word.InterruptedSurface=word.InterruptedCompanion=null;
            lastWithdrawal=Double.NegativeInfinity;
            Array.Clear(withdrawn,0,withdrawn.Length);
            missingMember=partialWordField=false;
            openingIncomplete=lastFieldUnresolved=contestedExample=false;
            recentContexts.Clear();
            comparisons=new VisualHistory();viewIdentity=null;
            // Keep the delivery watermark and auditory history. An object from
            // the old camera sequence cannot confirm a new sighting or outcome.
            tracks.Clear();referent=null;atSpeech=null;requiredRivals=null;
            seriesStart=Double.PositiveInfinity;
            foreach(var trial in CameraTrials()){
                if(now<trial.End)trial.Scene=null;
                trial.Frozen=true;
            }
            lookAt=-1;nextLook=0;
        }
        public void See(Bird bird,RoomItem[] items,DateTime sampled,DateTime delivered,TimeSpan? cameraTime)
        {
            if(items!=null)See(bird,new RoomObservation(items),sampled,delivered,cameraTime);
        }
        internal void See(Bird bird,RoomObservation observation,DateTime sampled,DateTime delivered,TimeSpan? cameraTime)
        {
            var items=observation.Items;
            if(bird.Action==Act.Uyuyor||bird.Paused||items==null||sampled<=lastFrame||sampled<firstGridCapture)return;
            double delay=(delivered-sampled).TotalSeconds;
            if(delay<0||delay>=DeliveryLimit||cameraTime.HasValue&&lastCameraTime.HasValue&&cameraTime.Value<=lastCameraTime.Value)return;
            double now=bird.ObservationTime,captured=now-delay;
            if(captured<0||captured<=lastCapture)return;
            if(captured<seriesStart||!VisualClock.By(captured,lastCapture+SightLifetime))seriesStart=captured;
            bool unresolved=observation.Unresolved;
            openingIncomplete=unresolved||observation.LostAtDelivery;
            // A capture still in the decoder when the gaze lost a member
            // can confirm a local class. It cannot count as a fresh view
            // of the set after the interruption or bridge a word across it.
            bool missing=openingIncomplete||observation.LostMember||
                !VisualClock.By(lastWithdrawal,captured);
            partialWordField=missingMember||missing;
            missingMember=missing;
            // Only distinct accepted captures can bridge a gap. Measure the
            // same interval for a quick and a slow speech decoder, hit or miss.
            foreach(var trial in CameraTrials()){
                if(trial.Scene==null||trial.Frozen||!VisualClock.By(captured,trial.End))continue;
                if(!VisualClock.By(captured,trial.Through+SightLifetime))trial.Scene=null;
                else {
                    trial.Through=captured;
                    // Camera scoring shares a denominator across classes.
                    // An unidentified candidate could be any of them. Skip
                    // this comparison for hits and misses alike, keeping the
                    // positive speech context and other senses independent.
                    if(openingIncomplete)trial.Incomplete=true;
                }
            }
            double preceding=lastCapture;
            lastCapture=captured;lastFrame=sampled;if(cameraTime.HasValue)lastCameraTime=cameraTime;
            // Both captures contribute to the appearance. A partly visible or
            // ambiguous object can still be a possible referent for the word.
            LaterObjects.Frame(captured,items,openingIncomplete);
            contestedExample=unresolved||lastFieldUnresolved;
            lastFieldUnresolved=unresolved;
            Covered.Sample(items,sampled,bird.Mind.Vision.Continuity);
            var seen=new HashSet<int>();
            var earlier=new ViewStamp();
            var map=bird.Mind.Language.VisualCodes;
            var capture=items.Length>1||items.Length==1&&items[0].Twins!=null?new VisualMap.Capture(map):null;
            foreach(var item in items){
                if(item.Class<1||item.Class>=80||!seen.Add(item.Class))continue;
                // This class was in the capture but has since left sight.
                // Keep membership for exclusion at word onset. Do not join
                // the old sample to the first new view across the break.
                if(!VisualClock.By(withdrawn[item.Class].Lost,captured)){
                    earlier.Add(item.Class,item.Twins!=null);
                    bool confirmed=withdrawn[item.Class].Confirmed;
                    withdrawn[item.Class].Accept(preceding,captured);
                    if(!withdrawn[item.Class].Confirmed)PendingClass(item.Class,captured);
                    else if(!confirmed)ConfirmContext(bird,item.Class,captured);
                    continue;
                }
                Track track;
                if(!tracks.TryGetValue(item.Class,out track)||!VisualClock.By(captured,track.Last+SightLifetime)){
                    viewIdentity=null;
                    tracks[item.Class]=new Track{Item=item,First=captured,Last=captured,Available=now,Anchor=item,StillSince=captured,
                        PatchAnchor=item,PatchSince=captured};
                    PendingClass(item.Class,captured);
                    continue;
                }
                var previous=track.Item;
                double previousCapture=track.Last;
                track.Previous=previous;
                // A class can reappear elsewhere with exactly the same colour
                // and outline. Preserve class evidence, but do not use that
                // jump as the second measurement of an individual appearance.
                bool overlapping=!item.SpatiallySeparate(previous);
                track.Stable=overlapping?Appearance.Joint(previous.Attributes,item.Attributes):null;
                track.Item=item;track.Last=captured;track.Available=now;
                if(!SameFootprint(previous,item)||track.PatchAnchor!=previous&&!SameFootprint(track.PatchAnchor,item)){
                    track.PatchAnchor=item;track.PatchSince=captured;
                    track.Glance=new GlanceEvidence();
                }
                if(!StationaryGroup(track.Anchor,item)){track.Anchor=item;track.StillSince=captured;}
                if(!track.Confirmed){
                    track.Confirmed=true;track.ConfirmedAt=now;
                    if(bird.Mind.Vision.Appear(item.Class,captured)){
                        track.AwaitingSample=true;
                        track.Motion=bird.Mind.Vision.ExpectMotion(item.Class);
                        // A result between image capture and confirmation
                        // makes this opportunity ambiguous in either direction.
                        if(!VisualClock.By(captured,lastVisualOutcome)){
                            track.OutcomeThrough=captured+OutcomeWindow;
                            track.Neural=bird.Mind.Vision.BeginCue(bird,item.Class);
                        }
                    }
                    ConfirmContext(bird,item.Class,captured);
                }else if(track.OutcomeThrough.HasValue&&!VisualClock.By(captured,track.OutcomeThrough.Value)){
                    // This track has stayed in view through the whole opportunity.
                    bird.Mind.Vision.Outcome(item.Class,-1,0);track.OutcomeThrough=null;
                    if(track.Neural!=null)track.Neural.Complete(-1,0);
                    track.Neural=null;
                }
                // Entry into the frame may be blurred or partially hidden.
                // Spend this encounter's single update on the first stable pair.
                bool stable=track.Stable!=null&&Appearance.Consistent(previous.Attributes,item.Attributes)&&Silhouette.Agree(previous.Contour,item.Contour);
                bool independent=stable&&track.AwaitingSample&&VisualClock.By(captured,track.First+OutcomeWindow);
                // Preserve the single direction sample per encounter. A
                // separate prediction concerns change within that encounter.
                if(track.Turn!=null){
                    if(!stable||contestedExample||!PendingTurn.ClearView(item)||
                        track.Turn.Finished(bird.Mind.Vision,item,sampled))track.Turn=null;
                }
                if(track.Motion!=null&&overlapping&&item.MotionDirection.HasValue&&item.Twins==null&&previous.Twins==null&&
                    VisualClock.By(captured,track.First+OutcomeWindow)&&bird.Mind.Vision.ObserveDirection(track.Motion,item.MotionDirection.Value)){
                    if(stable&&!contestedExample&&PendingTurn.ClearView(previous)&&PendingTurn.ClearView(item))
                        track.Turn=bird.Mind.Vision.AnticipateTurn(item.Class,sampled,item.MotionDirection.Value);
                    track.Motion=null;
                }
                var code=stable?map.Encode(item.Class,track.Stable,previous,item,independent,null,capture):null;
                if(independent&&!contestedExample&&track.PatchSince<captured&&SameFootprint(previous,item))
                    map.MeasureChange(code,previous,item,capture);
                // Two local detections can confirm the class even when one
                // fell outside the appearance budget. Leave its bands empty.
                if(code==null&&overlapping&&item.Twins==null&&previous.Twins==null&&
                    (item.AppearanceDeferred||previous.AppearanceDeferred))code=VisualMap.ClassOnly(item.Class);
                var previousExample=track.Example;
                if(stable&&!independent&&VisualClock.By(captured,track.First+OutcomeWindow))
                    code=CompleteSingleView(map,track,previous,item,code,capture);
                // Date a stable feature from the first of its two contributing
                // captures. Further looks at that feature do not move the onset.
                if(!Consistent(track.Code,code)){
                    track.DetailFrom=previousCapture;
                    if(viewIdentity!=null&&(track.Example==null||!track.Example.Refines(previousExample)))viewIdentity=null;
                }
                // Only an uninterrupted ambiguous observation may carry
                // alternatives. Never recover them from a hidden or later view.
                uint options=stable&&!contestedExample&&track.PatchSince<captured&&
                    (independent||track.HueOptions!=0)&&!VisualMap.HasBand(code,2)?
                    map.HueOptions(track.Stable,previous,item,capture):0;
                track.HueOptions=independent||options==track.HueOptions?options:0;
                if(independent&&options!=0)
                    track.EstablishedHues=(1u<<(capture==null?map.Colours.Count:capture.Colours))-1;
                track.Code=code;
                if(track.PatchSince<captured)
                    track.Glance.Observe(contestedExample?null:code,previousCapture,captured,SightLifetime);
                if(independent){
                    track.AwaitingSample=false;
                    track.Example=new VisualExample{Kind=item.Class,Activity=track.Stable,Code=track.Code};
                    track.Source=new PairSource{Kind=item.Class,First=track.Code};
                }
                if(track.Example!=null&&!Consistent(track.Example.Code,track.Code))track.Example=null;
                if(track.Source!=null&&track.Source.Second==null&&track.Example==null)track.Source=null;
                bool comparing=VisualClock.By(captured,track.First+OutcomeWindow);
                if(comparing)CompareTwins(map,track,previous,item,capture,previousCapture);
                if(item.Twins==null||previous.Twins==null)track.Members=null;
                else ObserveMembers(map,track,previous.Twins,item.Twins,capture,previousCapture,
                    comparing?track.Source:null);
            }
            if(capture!=null)capture.Commit();
            foreach(var id in tracks.Keys.Where(k=>!seen.Contains(k)).ToArray()){
                viewIdentity=null;tracks.Remove(id);
            }
            RecordView(captured,missing,earlier);
            foreach(var item in pending)if(item.OpeningSeries==CameraSeries&&VisualClock.By(captured,item.At)){
                // Captures are strictly ordered. No post-word frame has
                // contributed yet. Replace only the visual part of this
                // pending scene, including the case of an empty opening.
                // Keep earlier confirmed encounters on their original clock.
                for(int k=LanguageMemory.ObjectStart;k<last.Length;k++)
                    item.Scene[k]=CameraWeight(item.At,Math.Min(item.At,last[k]));
                Objects(item.At,item.Scene,true);
                OpeningFrame(item,now,observation.LostMember?null:items,preceding);
            }
            EndContexts(now);
            if(now>=nextLook||!tracks.ContainsKey(lookAt))SelectObject(bird,now);
        }
        static bool SameFootprint(RoomItem a,RoomItem b){
            if(a.Twins!=null||b.Twins!=null||a.Clipped||b.Clipped||!a.VisibleExtent.HasValue||!b.VisibleExtent.HasValue)return false;
            var before=a.VisibleExtent.Value;var after=b.VisibleExtent.Value;
            // The greater shift of the two opposite edges is the shift of
            // the centre plus the change in half-extent on that axis.
            // A small object can leave its earlier patch entirely while its
            // displacement still fits the camera-wide jitter allowance.
            return !a.SpatiallySeparate(b)&&Math.Abs(a.X-b.X)+Math.Abs(before.Width-after.Width)<.06&&
                Math.Abs(a.Y-b.Y)+Math.Abs(before.Height-after.Height)<.06;
        }
        static bool Stationary(RoomItem a,RoomItem b){
            return SameFootprint(a,b)&&Appearance.Consistent(a.Attributes,b.Attributes)&&Silhouette.Agree(a.Contour,b.Contour);
        }
        static bool CompatibleView(RoomItem a,RoomItem b){
            return a.Contour!=null&&Stationary(a,b)&&Appearance.Joint(a.Attributes,b.Attributes)!=null;
        }
        static bool MatchTwins(RoomItem[] before,RoomItem[] current,out bool swapped){
            // Stacked objects can exchange horizontal order after a pixel of jitter.
            bool direct=CompatibleView(before[0],current[0])&&CompatibleView(before[1],current[1]);
            swapped=CompatibleView(before[0],current[1])&&CompatibleView(before[1],current[0]);
            return direct!=swapped;
        }
        static bool StationaryGroup(RoomItem anchor,RoomItem current){
            if(anchor.Twins==null||current.Twins==null)return Stationary(anchor,current);
            bool swapped;
            return MatchTwins(anchor.Twins,current.Twins,out swapped);
        }
        static bool KeepsFineFeatures(double[] earlier,double[] current){
            for(int j=VisualMap.Hue;j<VisualMap.Width;j++)if(earlier[j]>0&&current[j]!=earlier[j])return false;
            return true;
        }
        static double[] CompleteSingleView(VisualMap map,Track track,RoomItem before,RoomItem current,double[] code,VisualMap.Capture capture){
            var example=track.Example;
            if(example==null||track.Source==null||track.Source.Second!=null)return code;
            bool hadHue=VisualMap.HasBand(example.Code,2),hadOutline=VisualMap.HasBand(example.Code,3);
            if(hadHue&&hadOutline)return code;
            if(!KeepsFineFeatures(example.Code,code)||!Stationary(before,current)||
                !Appearance.Consistent(example.Activity,track.Stable))return code;
            var next=map.Encode(current.Class,track.Stable,before,current,true,example.Code,capture);
            if(hadHue!=VisualMap.HasBand(next,2)||hadOutline!=VisualMap.HasBand(next,3)){
                track.Example=example.WithFeatures(track.Stable,next);
                track.Source.First=next;
            }
            return next;
        }
        void ObserveMembers(VisualMap map,Track track,RoomItem[] old,RoomItem[] seen,VisualMap.Capture capture,
                            double before,PairSource current){
            // Match positions independently of the disputed features. Never
            // transfer a colour dispute by detection order or across a gap.
            bool direct=SameFootprint(old[0],seen[0])&&SameFootprint(old[1],seen[1]);
            bool swapped=SameFootprint(old[0],seen[1])&&SameFootprint(old[1],seen[0]);
            if(direct==swapped){track.Members=null;return;}
            if(track.Members==null)track.Members=new[]{new MemberView(),new MemberView()};
            else if(swapped)Array.Reverse(track.Members);
            for(int i=0;i<2;i++){
                var a=old[swapped?1-i:i];var b=seen[i];
                var member=track.Members[i];
                if(member.Anchor==null||!SameFootprint(member.Anchor,b)){
                    member.Anchor=b;member.Glance=new GlanceEvidence();
                }
                double[] code=null;
                if(!contestedExample&&CompatibleView(a,b)){
                    // Reuse a pair measured on this capture only. Otherwise
                    // read the existing prototypes without adapting them.
                    code=current!=null&&current.Second!=null?(i==0?current.First:current.Second):
                        map.Encode(b.Class,Appearance.Joint(a.Attributes,b.Attributes),a,b,false,null,capture);
                }
                member.Glance.Observe(code,before,track.Last,SightLifetime);
                member.Evidence=code==null?null:member.Glance.ForWords(code);
            }
        }
        static void CompareTwins(VisualMap map,Track track,RoomItem before,RoomItem current,VisualMap.Capture capture,double previousCapture){
            if(track.Source!=null&&track.Source.Second==null)return;
            if(!track.AwaitingSample&&track.Source==null)return;
            if(before.Twins==null||current.Twins==null){track.Source=null;return;}
            var old=before.Twins;var seen=current.Twins;
            bool swapped;
            if(!MatchTwins(old,seen,out swapped)){track.Source=null;return;}
            var codes=new double[2][];
            var stable=new double[2][];
            for(int i=0;i<2;i++){
                var a=old[i];var b=seen[swapped?1-i:i];
                stable[i]=Appearance.Joint(a.Attributes,b.Attributes);
                codes[i]=map.Encode(current.Class,stable[i],a,b,track.AwaitingSample,null,capture);
            }
            if(track.AwaitingSample){
                track.AwaitingSample=false;
                track.Source=new PairSource{Kind=current.Class};
                track.TwinsFrom=previousCapture;
            }else{
                var previous=new[]{track.Source.First,track.Source.Second};
                // Keep what was already measured attached to the same physical
                // member. A later clear view can fill an unmeasured band only.
                for(int i=0;i<2;i++)if(!KeepsFineFeatures(previous[i],codes[i])){track.Source=null;return;}
                for(int i=0;i<2;i++){
                    if(VisualMap.HasBand(previous[i],2)&&VisualMap.HasBand(previous[i],3))continue;
                    codes[i]=map.Encode(current.Class,stable[i],old[i],seen[swapped?1-i:i],true,previous[i],capture);
                    if(!Consistent(previous[i],codes[i]))track.TwinsFrom=previousCapture;
                }
            }
            // Maintain indexing in the current camera order for the next
            // correspondence, retaining the original comparison ticket.
            track.Source.First=codes[swapped?1:0];
            track.Source.Second=codes[swapped?0:1];
        }
        PairFrame PairAt(double speechAt,double availableAt){
            if(contestedExample)return null;
            Track a=null,b=null;
            foreach(var track in tracks.Values){
                if(!track.Visible(availableAt))return null;
                // A previously stationary backdrop is neither an extra
                // comparison target nor a reason to invent a missing feature.
                if(!VisualClock.By(speechAt,track.StillSince+OutcomeWindow))continue;
                if(!VisualClock.By(speechAt,track.First+OutcomeWindow)||track.Source==null)return null;
                if(a==null)a=track;
                else if(b==null)b=track;
                else return null;
            }
            if(a==null)return null;
            if(b==null)return a.Source.Second==null?null:PairFrame.Make(a.Source,a.Source,a.TwinsFrom);
            if(a.Source.Second!=null||b.Source.Second!=null)return null;
            // Both captures contributed to the apparent colour and outline.
            // One newly separated pair cannot resolve either object's earlier shared pixels.
            if(a.Previous==null||b.Previous==null||a.Previous.Bounds.IntersectsWith(b.Previous.Bounds)||
                a.Item.Bounds.IntersectsWith(b.Item.Bounds))return null;
            return PairFrame.Make(a.Source,b.Source,Math.Max(a.DetailFrom,b.DetailFrom));
        }
        VisualExample ExampleAt(double now){
            if(contestedExample)return null;
            // Bind only what was already confirmed when the utterance arrived.
            // Decoding latency must not substitute a later object or a later colour.
            Track candidate=null;
            foreach(var track in tracks.Values){
                if(!VisualClock.By(now,track.Last+SightLifetime))continue;
                if(!VisualClock.By(now,track.First+OutcomeWindow))return null;
                if(candidate!=null||!track.Visible(now)||track.Example==null||track.Example.Consumed||track.Stable==null)return null;
                candidate=track;
            }
            if(candidate==null)return null;
            var same=Appearance.Joint(candidate.Example.Activity,candidate.Stable);
            if(same==null||!Appearance.Consistent(candidate.Example.Activity,candidate.Stable))return null;
            return candidate.Example;
        }
        // Keep the observed scene separate from the later inferred referent.
        VisualField FieldAt(double now){
            if(contestedExample||tracks.Count==0||tracks.Values.Any(t=>!t.Visible(now)||t.Code==null))return null;
            var examples=tracks.Values.Where(t=>t.Example!=null&&VisualClock.By(now,t.First+OutcomeWindow)&&
                Appearance.Consistent(t.Example.Activity,t.Stable)).Select(t=>t.Example).ToArray();
            // A consumed example still identifies the same brief view. Only
            // VisualField.Consume can grant a new visual observation.
            if(viewIdentity==null&&examples.Length>0)viewIdentity=new object();
            var items=tracks.ToDictionary(p=>p.Key,p=>p.Value.Code);
            Dictionary<int,double[]> evidence=null;
            Dictionary<int,uint> options=null;
            uint established=uint.MaxValue;
            foreach(var pair in tracks){
                if(pair.Value.HueOptions!=0){
                    if(options==null)options=new Dictionary<int,uint>();
                    options.Add(pair.Key,pair.Value.HueOptions);
                    established&=pair.Value.EstablishedHues;
                }
                if(!pair.Value.Glance.Disputed)continue;
                if(evidence==null)evidence=new Dictionary<int,double[]>(items);
                evidence[pair.Key]=pair.Value.Glance.ForWords(pair.Value.Code);
            }
            return new VisualField(items,tracks.ToDictionary(p=>p.Key,p=>p.Value.Stable),examples,evidence){
                    Captured=lastCapture,History=comparisons,HueOptions=options,EstablishedHues=established,
                    View=examples.Length>0?viewIdentity:null};
        }
        static bool Consistent(double[] a,double[] b){
            if(a==null||b==null||a.Length!=b.Length)return false;
            for(int i=0;i<a.Length;i++)if(Math.Abs(a[i]-b[i])>.25)return false;
            return true;
        }
        Track referent;
        uint requiredHues;
        List<int> requiredRivals;
        VisualField atSpeech;
        bool Current(VisualField field,double at,double now){
            if(contestedExample||field==null||field.Items.Count!=tracks.Count)return false;
            foreach(var pair in field.Items){
                Track track;
                if(!tracks.TryGetValue(pair.Key,out track)||track.ConfirmedAt>at||!track.Visible(now))return false;
                // A field with only the class recorded can keep that evidence
                // across later detail on the same uninterrupted footprint.
                // The original field never receives the new features.
                if(field.Legacy[pair.Key]==null&&track.Stable!=null&&track.Code!=null&&track.PatchSince<field.Captured)continue;
                if(!(Consistent(pair.Value,track.Code)||field.Refined(pair.Key,track.Example))||
                    (field.Legacy[pair.Key]!=null||track.Stable!=null)&&
                    !Appearance.Consistent(field.Legacy[pair.Key],track.Stable))return false;
            }
            return true;
        }
        internal int BoundKind(double now){
            if(referent==null||requiredHues!=0&&requiredHues!=referent.HueOptions||
                now<decodedAt||now>predictionUntil||!Current(atSpeech,attentionAt,now))return -1;
            if(requiredRivals!=null)foreach(int kind in requiredRivals)
                if(tracks[kind].HueOptions==0||tracks[kind].HueOptions!=atSpeech.Options(kind))return -1;
            return referent.Item.Class;
        }
        struct AlternativeHue {
            internal int First,Second;
            internal double Gain;
            internal static uint Mask(int a,int b){
                return (1u<<(a-VisualMap.Hue))|(1u<<(b-VisualMap.Hue));
            }
        }
        const double CueFloor=.16;
        static double FeatureFit(WordExperience word,LanguageMemory memory,double access,out int channel,out int other){
            var links=word.Concepts;
            double gain=links.Tuning(memory.ContextFrequency,memory.VisualCodes,out channel,out other);
            if(other<0||access*gain>CueFloor)return gain;
            // An uncertain extension to a neighbouring shade need not
            // erase a strong, narrower association with one of its members.
            int fine;
            double narrow=links.Tuning(memory.ContextFrequency,out fine);
            if((fine==channel||fine==other)&&narrow>gain){
                channel=fine;other=-1;
                return narrow;
            }
            return gain;
        }
        // Use the same reading in both directions. A conjunction refines
        // a weaker component, never an unrelated feature or a shade pair.
        // Return the unscaled gain. Each caller applies retrieval decay once.
        static double ConceptFit(WordExperience word,LanguageMemory memory,double access,out int channel,out int other,out int form){
            double gain=FeatureFit(word,memory,access,out channel,out other);
            int hue;
            double joint=word.Concepts.JointTuning(out hue,out form);
            if(access*joint>CueFloor&&(access*gain<=CueFloor||
                other<0&&(channel==hue||channel==form)&&access*joint>access*gain+.04)){
                channel=hue;other=-1;
                return joint;
            }
            form=-1;
            return gain;
        }
        void Bind(Bird bird,SpeechEpisode item,LanguageMemory memory,double now){
            referent=null;atSpeech=null;requiredRivals=null;
            if(item.Field==null||item.Field.Items.Count<2||!Current(item.Field,item.At,now))return;
            var demand=new double[VisualMap.Width];
            List<AlternativeHue> alternatives=null;
            int agreed=0;
            var old=new double[Appearance.Width];
            foreach(var token in item.Tokens){
                var word=memory.Lookup(token.Key);
                if(word==null)continue;
                double access=word.Access(bird,item.At);
                int channel;
                if(word.Concepts.Mass<3.5){
                    double original=access*word.Attributes.Tuning(memory.VisualBackground,out channel);
                    if(original>CueFloor)old[channel]=Math.Max(old[channel],original);
                }else{
                    int other,form;
                    double gain=access*ConceptFit(word,memory,access,out channel,out other,out form);
                    if(form>=0){
                        demand[channel]=Math.Max(demand[channel],gain);
                        demand[form]=Math.Max(demand[form],gain);
                        continue;
                    }
                    if(gain<=CueFloor){
                        VisualAgreement pair;
                        double same=access*word.Concepts.AgreementFit(memory.ContextFrequency,memory.VisualCodes,out pair);
                        if(same>CueFloor){
                            int kind=item.Field.Layout==null?0:item.Field.Layout.Candidate(pair.Key);
                            if(same*VisualAgreement.Margin(item.Field,pair.Hue,pair.Form,kind)<=CueFloor||
                                agreed!=0&&agreed!=kind)agreed=-1;
                            else agreed=kind;
                        }
                        continue;
                    }
                    if(other<0)demand[channel]=Math.Max(demand[channel],gain);
                    else{
                        if(alternatives==null)alternatives=new List<AlternativeHue>();
                        alternatives.Add(new AlternativeHue{First=channel,Second=other,Gain=gain});
                    }
                }
            }
            if(alternatives==null&&demand.Max()==0&&old.Max()==0){
                // A shared referent does not settle which property the word
                // denotes. It neither overrides nor strengthens a clear cue.
                if(agreed>0){
                    referent=tracks[agreed];atSpeech=item.Field;requiredHues=0;
                    // Unlike a conjunction, each reading must stand alone.
                    // Losing any shade exclusion can break the colour reading
                    // even when the shape still identifies a unique object.
                    if(atSpeech.Incomplete[2]&&atSpeech.HueOptions!=null)
                        requiredRivals=new List<int>(atSpeech.HueOptions.Keys);
                }
                return;
            }
            // Bound the match over every completion of the missing bands.
            // The conjunction has lower bound zero if any demanded feature
            // is unreadable. Its upper bound still includes all measured
            // features of this object. Never fill gaps from another object.
            double best=0,rival=0;Track candidate=null;
            List<KeyValuePair<int,double>> bounded=null;
            foreach(var pair in item.Field.Evidence){
                bool complete=true,excluded=false;
                uint options=item.Field.Options(pair.Key);
                uint possible=options!=0&&tracks[pair.Key].HueOptions==options?
                    item.Field.PossibleHues(pair.Key):uint.MaxValue;
                double upper=1;
                for(int i=0;i<demand.Length;i++)if(demand[i]>0){
                    int band=VisualMap.Band(i);
                    bool known=VisualMap.HasBand(pair.Value,band);
                    if(!known&&band==2&&(possible&(1u<<(i-VisualMap.Hue)))==0)excluded=true;
                    complete&=known;
                    upper=Math.Min(upper,known?pair.Value[i]*demand[i]:demand[i]);
                }
                if(alternatives!=null)foreach(var hue in alternatives){
                    bool known=VisualMap.HasBand(pair.Value,2);
                    uint mask=AlternativeHue.Mask(hue.First,hue.Second);
                    if(!known&&(possible&mask)==0)excluded=true;
                    complete&=known||options==mask&&
                        tracks[pair.Key].HueOptions==options;
                    double match=known?Math.Max(pair.Value[hue.First],pair.Value[hue.Second]):1;
                    upper=Math.Min(upper,match*hue.Gain);
                }
                var legacy=item.Field.Legacy[pair.Key];
                for(int i=0;i<old.Length;i++)if(old[i]>0){
                    bool known=Appearance.Measured(legacy,i)&&(i>=Appearance.Hues||!item.Field.DisputedColour(pair.Key));
                    complete&=known;
                    upper=Math.Min(upper,known?legacy[i]*old[i]:old[i]);
                }
                // Keep the upper bound without colour exclusion. If another
                // feature already rules out this rival, losing its hue set
                // should not invalidate the result.
                if(excluded){
                    if(bounded==null)bounded=new List<KeyValuePair<int,double>>();
                    bounded.Add(new KeyValuePair<int,double>(pair.Key,upper));
                    continue;
                }
                // Preserve an earlier incomplete rival even if a stronger
                // fully measured candidate replaces the current best.
                if(complete&&upper>best){
                    rival=Math.Max(rival,best);best=upper;candidate=tracks[pair.Key];
                }else rival=Math.Max(rival,upper);
            }
            if(best>CueFloor&&best-rival>.08){
                referent=candidate;atSpeech=item.Field;
                requiredHues=alternatives==null?0:item.Field.Options(candidate.Item.Class);
                if(bounded!=null)foreach(var limit in bounded)if(best-limit.Value<=.08){
                    if(requiredRivals==null)requiredRivals=new List<int>();
                    requiredRivals.Add(limit.Key);
                }
            }
        }
        // Both components must be measured on the very same surface.
        // Several complete matches establish presence, not a unique referent.
        double JointMatch(Track track,int hue,int form){
            if(contestedExample)return 0;
            if(track.Item.Twins!=null){
                var pair=track.Members;
                return pair==null?0:Math.Max(pair[0].Match(hue,form),pair[1].Match(hue,form));
            }
            if(track.Code==null||track.Glance.Disputes(2)||track.Glance.Disputes(VisualMap.Band(form)))return 0;
            return Math.Min(track.Code[hue],track.Code[form]);
        }
        internal double AttributeFit(Bird bird,WordExperience word,LanguageMemory memory){
            bool learned=word.Concepts.Mass>=3.5;
            if(!learned&&word.Attributes.Mass<3.5)return 0;
            int channel,other,form;
            double gain=ConceptFit(word,memory,word.Access(bird,bird.ObservationTime),out channel,out other,out form);
            if(learned&&gain<=0)return 0;
            double best=0;int kind=BoundKind(bird.ObservationTime);
            foreach(var track in tracks.Values)if((kind<0||track.Item.Class==kind)&&track.Visible(bird.ObservationTime)){
                // Consult the same sensory evidence as the frozen view.
                // Keep the raw code for continuity and avoid copying it
                // for every word. Both members of a shade pair use hue.
                if(!learned){
                    best=Math.Max(best,word.Attributes.Fit(track.Stable,memory.VisualBackground,track.Glance.Disputes(2)));
                    continue;
                }
                if(form>=0){
                    best=Math.Max(best,gain*JointMatch(track,channel,form));
                    continue;
                }
                if(track.Code==null||track.Glance.Disputes(VisualMap.Band(channel)))continue;
                var code=track.Code;
                double match=other<0?code[channel]:Math.Max(code[channel],code[other]);
                if(other>=0&&track.HueOptions==AlternativeHue.Mask(channel,other))match=1;
                best=Math.Max(best,gain*match);
            }
            return best;
        }
        void SelectObject(Bird bird,double now)
        {
            if(now<nextLook&&lookAt<0)return;
            nextLook=now+3;lookAt=-1;
            var visible=tracks.Where(pair=>pair.Value.Visible(now)).ToArray();
            if(visible.Length==0)return;
            var orient=MotorPool.Alternatives(bird,visible.Length+1);
            orient.Project(visible.Length,bird.Stress);orient.Project(visible.Length,bird.Fatigue);
            for(int i=0;i<visible.Length;i++)
                orient.Project(i,bird.Mind.Vision.Interest(bird,visible[i].Key,now-visible[i].Value.First,visible[i].Value.Neural));
            int fired=orient.Recruit(bird);if(fired>=0&&fired<visible.Length)lookAt=visible[fired].Key;
        }
        public double VisualInterest(Bird bird)
        {
            double best=0,now=bird.ObservationTime;
            foreach(var pair in tracks)if(pair.Value.Visible(now))
                best=Math.Max(best,bird.Mind.Vision.Interest(bird,pair.Key,now-pair.Value.First,pair.Value.Neural));
            return best;
        }
        public RoomItem AttendedObject(Bird bird,double now)
        {
            var named=NamedObject(now);if(named!=null)return named;
            Track track;
            return tracks.TryGetValue(lookAt,out track)&&track.Visible(now)?track.Item:null;
        }
        void VisualOutcome(Bird bird,int result){
            double now=bird.ObservationTime;
            lastVisualOutcome=now;
            var open=tracks.Where(p=>p.Value.OutcomeThrough.HasValue&&now>=p.Value.ConfirmedAt&&VisualClock.By(now,p.Value.OutcomeThrough.Value)).ToArray();
            var candidates=open.Where(p=>p.Value.Visible(now)&&now>p.Value.ConfirmedAt).ToArray();
            foreach(var p in candidates){
                bird.Mind.Vision.Outcome(p.Key,result,1.0/candidates.Length);
                if(p.Value.Neural!=null)p.Value.Neural.Complete(result,1.0/candidates.Length);
            }
            // An event during a blind interval cannot later become evidence that
            // nothing happened. Nor can coincident timestamps establish an order.
            foreach(var p in open){p.Value.OutcomeThrough=null;p.Value.Neural=null;}
        }
        public RoomItem NamedObject(double time)
        {
            Track track;
            return time>=decodedAt&&time<=predictionUntil&&tracks.TryGetValue(namedObject,out track)&&track.Visible(time)?track.Item:null;
        }
        static double VisibleWeight(double time,double first){
            return .18+.82*Math.Exp(-Math.Max(0,time-first)/18);
        }
        void Objects(double time,double[] scene,bool openingCorrection=false)
        {
            foreach(var pair in tracks){
                var track=pair.Value;
                // Only a correction of a pending opening uses capture time.
                // Current perception still requires delivery by this instant.
                if(openingCorrection){
                    if(!track.Confirmed||!VisualClock.By(track.Last,time)||
                        !VisualClock.By(time,track.Last+SightLifetime))continue;
                }else if(!track.Visible(time))continue;
                int k=LanguageMemory.ObjectStart+pair.Key;
                scene[k]=Math.Max(scene[k],VisibleWeight(time,track.First));
            }
        }
        WordExperience spoken;
        double spokenAt;
        const double ReplyWindow=8;
        Person listener;
        internal void Said(Bird bird,Motif voice)
        {
            // A new call may fall between life ticks, after the previous
            // opportunity already ended. Settle that observation first.
            Answer(bird,-1);
            spoken=null;listener=null;
            if(voice==null||voice.Number>=0||!bird.PersonSeen||bird.Muted||bird.Paused||bird.Action==Act.Uyuyor)return;
            spoken=bird.Mind.Language.Entries.FirstOrDefault(e=>e.Voice==voice);
            spokenAt=bird.ObservationTime;listener=bird.VisiblePerson;
        }
        internal void PersonChanged(Bird bird)
        {
            if(!bird.PersonSeen||listener!=bird.VisiblePerson){spoken=null;listener=null;}
        }
        void Answer(Bird bird,int eventIndex)
        {
            if(spoken==null)return;
            if(bird.Paused||bird.Action==Act.Uyuyor){spoken=null;listener=null;return;}
            PersonChanged(bird);if(spoken==null)return;
            double age=bird.ObservationTime-spokenAt;
            if(age<0||age>ReplyWindow+1){spoken=null;listener=null;return;}
            // Same-stamp observations do not establish which event came
            // first. The next life tick can close an unanswered window.
            if(age==0||eventIndex<0&&age<ReplyWindow)return;
            if(age>=ReplyWindow)eventIndex=-1;
            spoken.Bids=.90*spoken.Bids+1;
            for(int i=0;i<spoken.Replies.Length;i++)spoken.Replies[i]=.90*spoken.Replies[i]+(i==eventIndex?1:0);
            spoken=null;listener=null;
        }
        readonly double[] last=Enumerable.Repeat(Double.NegativeInfinity,LanguageMemory.Dimensions).ToArray();
        readonly List<SpeechEpisode> pending=new List<SpeechEpisode>();
        double attentionAt=Double.NegativeInfinity,interest,predictionUntil=Double.NegativeInfinity;
        double decodedAt=Double.NegativeInfinity;
        long nextOrder,attendedOrder;
        double lastNonverbalEnd=double.NegativeInfinity;
        Place? prediction;
        internal Place? Expected(double time){return time>=decodedAt&&time<=predictionUntil?prediction:null;}
        internal double Alert(double time){return time<decodedAt?0:interest*Math.Exp(-(time-attentionAt)/1.15);}
        void ForecastLaterObjects(LanguageMemory memory,SpeechEpisode item,double now){
            LaterObjects.Expire(now);
            if(item.Tokens.Count!=1||!item.Clock.HasValue||item.OpeningSeries!=CameraSeries)return;
            var token=item.Tokens[0];
            var clock=item.Clock.Value;
            double first,end;
            if(token.IncompleteSequence||!clock.TryClip(out first,out end)||!VisualClock.By(end,now)||
                !(clock.EndOf(token)>=0&&Math.Round(token.End*Acoustics.Rate)>Math.Round(token.Start*Acoustics.Rate))||
                token.CoreEndSample.HasValue&&token.CoreEndSample.Value<Math.Round(token.End*Acoustics.Rate))return;
            var known=memory.Lookup(token.Key);
            if(known==null)return;
            double previous=known.LastEvidence;
            foreach(var prior in pending){
                if(prior==item)break;
                previous=LanguageMemory.PendingEvidence(token.Key,prior,previous,now);
            }
            if(WordClock.Interval(clock.EndOf(token),previous)<WordExperience.RepeatInterval)return;
            // Turning away can retire a track without a new camera sample.
            // Use the accepted capture for exclusion only. Do not revive the
            // object or count a sighting when sight is restricted.
            var opening=openingIncomplete||lastCapture<seriesStart||views.Count==0?null:views.Last().Kinds();
            LaterObjects.Start(known.Voice.Number,first,clock.CapturedAt(token.End),now,lastCapture,opening);
        }
        public void Recognized(Bird bird,SpeechEpisode item,List<HeardWord> tokens)
        {
            if(!Contains(item)||item.Tokens!=null||bird.Action==Act.Uyuyor||bird.Paused)return;
            double now=bird.ObservationTime;
            if(!(now>=item.At&&now-item.At<20)){Discard(item);return;}
            item.Tokens=tokens;
            // A receptive expectation, independent of the image and motor pathways.
            item.PairExpectation=PairPrediction.From(bird.Mind.Language,tokens);
            if(now-item.At>3||item.Order<attendedOrder)return;
            ForecastLaterObjects(bird.Mind.Language,item,now);
            if(item.RecallEligible&&item.RecallSession==bird.Attention.Recall.Session)
                bird.Attention.Recall.Cue(bird,item.At,item.SoundEnd,tokens.Select(t=>bird.Mind.Language.Lookup(t.Key))
                    .Where(w=>w!=null).Select(w=>w.Voice.Number).Distinct().ToArray());
            double best=0,second=0;int most=-1;
            var cues=new double[LanguageMemory.Dimensions];var scores=new double[cues.Length];
            double novelty=0;
            foreach(var token in tokens){
                var word=bird.Mind.Language.Lookup(token.Key);
                double access=word==null?0:word.Access(bird,item.At);
                novelty=Math.Max(novelty,word==null?1:1/(1+.16*word.Mass*access));
                if(word==null)continue;
                for(int k=0;k<cues.Length;k++){
                    cues[k]=1;scores[k]=Math.Max(scores[k],access*word.Fit(cues,bird.Mind.Language));cues[k]=0;
                }
            }
            for(int k=0;k<scores.Length;k++){
                if(scores[k]>best){second=best;best=scores[k];most=k;}
                else second=Math.Max(second,scores[k]);
            }
            attendedOrder=item.Order;decodedAt=now;attentionAt=item.At;interest=novelty;
            prediction=null;namedObject=-1;
            if(best>.18&&best-second>.08){
                if(most>=LanguageMemory.ObjectStart)namedObject=most-LanguageMemory.ObjectStart;
                if(most==(int)Surrounding.Food)prediction=Place.Yemlik;
                if(most==(int)Surrounding.Water)prediction=Place.Suluk;
                if(most==(int)Surrounding.Play)prediction=Place.Oyuncak;
            }
            predictionUntil=item.At+5;
            Bind(bird,item,bird.Mind.Language,now);
        }
        public void Clear(){
            LaterObjects.Clear();
            lastWithdrawal=Double.NegativeInfinity;
            Array.Clear(withdrawn,0,withdrawn.Length);
            missingMember=partialWordField=false;
            openingIncomplete=lastFieldUnresolved=contestedExample=false;
            Covered.Clear();views.Clear();
            roomWidth=roomHeight=0;firstGridCapture=DateTime.MinValue;
            CameraSeries++;
            comparisons=new VisualHistory();viewIdentity=null;referent=null;atSpeech=null;requiredRivals=null;tracks.Clear();
            lastFrame=DateTime.MinValue;lastCapture=lastVisualOutcome=Double.NegativeInfinity;seriesStart=Double.PositiveInfinity;
            lastCameraTime=null;lookAt=-1;nextLook=0;namedObject=-1;spoken=null;listener=null;prediction=null;
            predictionUntil=decodedAt=attentionAt=Double.NegativeInfinity;interest=0;
            pending.Clear();settling.Clear();recentContexts.Clear();nextOrder=attendedOrder=0;lastNonverbalEnd=double.NegativeInfinity;
            for(int k=0;k<last.Length;k++)last[k]=Double.NegativeInfinity;
        }
        public void Mark(Bird bird,Surrounding what)
        {
            if(bird.Action==Act.Uyuyor||bird.Paused)return;
            int k=(int)what;RecordContext(k,bird.ObservationTime);
            if(k<3){Answer(bird,k);VisualOutcome(bird,k);}
        }
        // All words precede the opening of a timed episode. Only the earliest
        // subsequent intake can be nearest. Preserve any earlier context and
        // care events independently, even if a refill arrives after the sip.
        internal sealed class Intake
        {
            double first,other;
            internal static void Record(SpeechEpisode item,int k,double at,double weight,bool ingested){
                if(!item.Clock.HasValue||k>(int)Surrounding.Water)return;
                var prior=item.Intake==null?null:item.Intake[k];
                if(prior!=null){
                    if(ingested)prior.first=Math.Min(prior.first,at);
                    else prior.other=Math.Max(prior.other,weight);
                }else if(ingested){
                    if(item.Intake==null)item.Intake=new Intake[(int)Surrounding.Water+1];
                    item.Intake[k]=new Intake{first=at,other=item.Scene[k]};
                }
            }
            internal double Evidence(IEnumerable<HeardWord> words,WordClock clock,double previous,double opened,double broad){
                if(other>=broad)return broad;
                double nearest=double.NaN;
                bool untimed=true;
                foreach(var word in words){
                    if(word.CoreEndSample.HasValue||!double.IsNaN(word.End))untimed=false;
                    double end=clock.CoreEnd(word,opened);
                    if(!(end>=0&&WordClock.Interval(end,previous)>=WordExperience.RepeatInterval))continue;
                    double age=clock.AgeAtIntake(word,opened,first,Window);
                    if(!double.IsNaN(age)&&(double.IsNaN(nearest)||age<nearest))nearest=age;
                }
                // Preserve the fallback for untimed lists. An observed
                // repetition must not regain the intake via that fallback.
                if(double.IsNaN(nearest))return untimed?broad:other;
                return Math.Min(broad,Math.Max(other,Weight(nearest)));
            }
        }
        internal void Ingested(Surrounding what,double tick){RecordContext((int)what,tick,true);}
        internal void LoseScreenContext(){last[(int)Surrounding.OtherBird]=Double.NegativeInfinity;}
        void RecordContext(int k,double at,bool ingested=false){
            last[k]=at;
            foreach(var item in pending)if(at>=item.At&&at<=item.At+Window){
                double weight=Weight(at-item.At);
                Intake.Record(item,k,at,weight,ingested);
                item.Scene[k]=Math.Max(item.Scene[k],weight);
            }
        }
        static double Weight(double age){return age>=0&&age<=Window?1-.40*age/Window:0;}
        static void Activity(Bird bird,double[] scene)
        {
            if(bird.Action==Act.Oynuyor)scene[(int)Surrounding.Play]=1;
            if(bird.ScreenBird)scene[(int)Surrounding.OtherBird]=Math.Max(.75,scene[(int)Surrounding.OtherBird]);
        }
        double[] Present(Bird bird,double at)
        {
            var result=new double[last.Length];
            for(int i=0;i<last.Length;i++)result[i]=i<LanguageMemory.ObjectStart?Weight(at-last[i]):CameraWeight(at,last[i]);
            Activity(bird,result);Objects(at,result);return result;
        }
        public double[] SpeakingContext(Bird bird)
        {
            var result=Present(bird,bird.ObservationTime);
            int kind=BoundKind(bird.ObservationTime);
            if(kind>0)for(int i=LanguageMemory.ObjectStart;i<result.Length;i++)
                if(i!=LanguageMemory.ObjectStart+kind)result[i]=0;
            double hunger=bird.Hunger,thirst=bird.Thirst;
            result[0]=Math.Max(result[0],Life.Unit((hunger-.28)/.55)*(bird.Bowl.Sum()<.02?1:.76));
            result[1]=Math.Max(result[1],Life.Unit((thirst-.27)/.55)*(bird.WaterBowl<.02?1:.76));
            return result;
        }
        public SpeechEpisode Begin(Bird bird,string session,bool shared=false,bool screenFresh=false,double soundEnd=double.NaN,
            PartnerInterval? overlap=null,WordClock? clock=null)
        {
            if(bird.Action==Act.Uyuyor||bird.Paused||pending.Count>=20)return null;
            double at=bird.ObservationTime;
            var episode=new SpeechEpisode{At=at,Order=++nextOrder,Scene=Present(bird,at),Session=session,Example=ExampleAt(at),
                Partner=shared||(!double.IsNaN(soundEnd)&&!overlap.HasValue)?null:bird.VisiblePerson,
                Station=bird.Station,Overlap=overlap,Clock=clock,
                SoundEnd=soundEnd,RecallSession=bird.Attention.Recall.Session,OpeningSeries=CameraSeries,
                RecallEligible=bird.Attention.Recall.Enabled&&!bird.Attention.Speaker.Enabled&&
                    !shared&&!bird.PersonSeen&&bird.VisiblePerson==null};
            episode.Field=FieldAt(at);
            episode.Comparison=PairAt(at,at);
            if(clock.HasValue){
                if(episode.Field!=null||episode.Example!=null)
                    episode.FeatureViews=EligibleViews(tracks.Values.Max(t=>t.DetailFrom));
                if(episode.Comparison!=null)
                    episode.Comparison.Views=EligibleViews(episode.Comparison.Since,episode.Comparison.Observation.ClassPair);
            }
            OpeningFrame(episode,at);
            if(episode.Camera!=null)episode.Sensors|=ReceptiveMemory.Camera;
            if(screenFresh)episode.Sensors|=ReceptiveMemory.Screen;
            pending.Add(episode);return episode;
        }
        public bool Contains(SpeechEpisode item){return pending.Contains(item);}
        public void Discard(SpeechEpisode item){pending.Remove(item);}
        internal Motif Nonverbal(Bird bird,SpeechEpisode item,byte[] features){
            if(item==null||item.Tokens!=null||!pending.Remove(item))return null;
            double age=bird.ObservationTime-item.At;
            if(!(age>=0&&age<3)||item.Order<attendedOrder)return null;
            double captured=item.At,start;
            if(item.Clock.HasValue){
                if(!item.Clock.Value.TryClip(out start,out captured)||!VisualClock.By(captured,bird.ObservationTime))return null;
                captured=Math.Min(captured,bird.ObservationTime);
                // Identical sample ends can round differently when the
                // capture queue changes. Keep the actual fractional clock.
                if(VisualClock.By(captured,lastNonverbalEnd))return null;
            }
            // No token boundaries are available for a nonverbal sound.
            var partner=item.Overlap.HasValue&&!item.Overlap.Value.Whole?null:item.Partner;
            Motif sound;
            if(!Acoustics.TryHear(bird,features,item.Session,partner,captured,item.Station,out sound))return null;
            if(sound!=null&&sound.Number>0&&item.RecallEligible&&item.RecallSession==bird.Attention.Recall.Session)
                bird.Attention.Recall.Cue(bird,captured,item.SoundEnd,sound.Number);
            attendedOrder=item.Order;
            if(item.Clock.HasValue)lastNonverbalEnd=captured;
            return sound;
        }
        public void Tick(Bird bird)
        {
            Answer(bird,-1);
            double now=bird.ObservationTime;
            LaterObjects.Expire(now);
            if(bird.Action==Act.Oynuyor)last[(int)Surrounding.Play]=now;
            // Begin snapshots objects already present. Later confirmations
            // contribute once in See, at capture time. Polling the same track
            // here would boost earlier deliveries at the next whole second.
            foreach(var item in pending)if(now>=item.At&&now<=item.At+Window)
                Activity(bird,item.Scene);
            EndContexts(now);
            // Contexts keep receiving observations while decoding. Commit in acquisition order.
            while(pending.Count>0){
                var item=pending[0];
                if(now<=item.At+Window||item.Tokens==null&&now<item.At+20)break;
                if(item.Tokens!=null){
                    var accepted=new ReceptiveWindow{Series=item.OpeningSeries};
                    var words=bird.Mind.Language.Learn(bird,item.Tokens,item.Scene,item.At,item.Session,item.Partner,
                        item.Example,item.Field,item.Sensors&~ReceptiveMemory.Camera,item.Overlap,accepted,item.Clock,item.PairExpectation,item.Comparison,item.FeatureViews,item.Intake);
                    // A late decoder may commit after the reset cleared
                    // recentContexts. Keep the evidence collected before
                    // that boundary but do not reopen the correction path.
                    if(item.OpeningSeries==CameraSeries&&accepted.Active.Count>0&&
                        lastCapture<item.At+Window&&now<item.At+Window+DeliveryLimit)
                        recentContexts.Add(new RecentContext{At=item.At,Scene=item.Scene,Words=accepted.Active});
                    if(words!=null&&item.Camera!=null&&item.Camera.Scene!=null){
                        item.Camera.Words=words;settling.Enqueue(item.Camera);
                    }
                }
                pending.RemoveAt(0);
            }
            SettleCamera(bird);
        }
    }
}
