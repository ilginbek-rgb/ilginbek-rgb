using System;
using System.Linq;
using System.Collections.Generic;

namespace Tunek
{
    // Stable individual differences, independent of the random sequence used for daily choices.
    public sealed class Aptitudes
    {
        public readonly double LearningRate, Retention, Exploration;
        public readonly double MaturityMidYears, ReproductiveResponsiveness;
        public Aptitudes(string identity)
        {
            uint state = 2166136261;
            foreach(char c in identity ?? "") state = unchecked((state ^ c) * 16777619u);
            LearningRate = .83 + .34 * Next(ref state);
            Retention = .80 + .40 * Next(ref state);
            Exploration = .85 + .30 * Next(ref state);
            MaturityMidYears = 3.5 + 2 * Next(ref state);
            ReproductiveResponsiveness = .65 + .35 * Next(ref state);
        }
        static double Next(ref uint state)
        {
            state = unchecked(1664525u * state + 1013904223u);
            return (state >> 8) / 16777216.0;
        }
    }

    // Sound associations belong to the consenting person's record and disappear with that record.
    public sealed class SoundLink
    {
        public int Number;
        public double Strength, Updated;
        public double LastExposure=-1;
        public int Pairings;
        public int Probes;
        // A joint prediction contributes a fraction of one observation.
        // Existing integer counts represent undivided observations.
        [System.ComponentModel.DefaultValue(0d)] public double SharedProbes;
        internal double ReviewMass {get{return Probes+SharedProbes;}}
        public double PredictionError;
        // Session-only permission to test a previously contradicted link.
        // A new pairing is not itself evidence that a prediction was right.
        int renewedSession=-1,renewedSeries;
        double lastReview=double.NegativeInfinity,lastCue=double.NegativeInfinity;
        internal void Paired(Bird b,double at){
            renewedSession=PredictionError>0&&ReviewMass>0&&at>lastReview&&
                b.Attention.Recall.Enabled&&!b.Attention.Speaker.Enabled?b.Attention.Recall.Session:-1;
            renewedSeries=b.Attention.Language.CameraSeries;
        }
        // Both timestamps may have been reconstructed from different
        // delivery delays. Keep the 30 s boundary inclusive on both paths.
        internal static bool SeparateExposure(double previous,double at){
            return VisualClock.By(previous+30,at);
        }
        internal bool TakeReview(Bird b,double captured){
            if(renewedSession!=b.Attention.Recall.Session||renewedSeries!=b.Attention.Language.CameraSeries||
                captured<=lastCue)return false;
            double last=Math.Max(LastExposure,lastCue);lastCue=captured;
            if(!SeparateExposure(last,captured))return false;
            renewedSession=-1;return true;
        }
        double RevisedError(double error,double share,double mass){
            return PredictionError+(error-PredictionError)*share/Math.Min(12,mass);
        }
        internal void Review(double error,double share,double at=double.NaN){
            renewedSession=-1;
            if(!double.IsNaN(at))lastReview=at;
            if(share==1)Probes=Math.Min(1000000000,Probes+1);
            else SharedProbes=Math.Min(1000000000,SharedProbes+share);
            PredictionError=RevisedError(error,share,ReviewMass);
        }
        // Estimate the effect of one contrary view without recording a trial.
        internal double RecallSignal(Bird bird,double at,out double afterMismatch){
            double basis=Association(bird,at);
            double mass=ReviewMass,next=Math.Min(1000000000,Probes+1)+SharedProbes;
            afterMismatch=basis*(1-RevisedError(1,1,next)*next/(next+4));
            return basis*(1-PredictionError*mass/(mass+4));
        }
        internal double Association(Bird bird,double at){return EvidenceAt(bird,at)*Pairings/(Pairings+2.0);}
        public double Evidence(Bird bird)
        {
            return EvidenceAt(bird,bird.ObservationTime);
        }
        internal double EvidenceAt(Bird bird,double at)
        {
            double days = Math.Max(0,at-Updated)/86400;
            return Strength * Math.Pow(.5, days / (8 * bird.Traits.Retention));
        }
    }

    public static class SocialLearning
    {
        public static void Hear(Bird bird, Motif sound)
        {
            Hear(bird,bird.VisiblePerson,sound,bird.ObservationTime);
        }
        internal static void Hear(Bird bird,Person person,Motif sound,double at,double? through=null)
        {
            double last=through??at;
            if(person==null||!bird.People.Contains(person)||!(at>=0&&last>=at&&last<=bird.ObservationTime))return;
            var link = person.SoundLinks.FirstOrDefault(x => x.Number == sound.Number);
            if(link == null) {
                link = new SoundLink { Number = sound.Number };
                person.SoundLinks.Add(link);
            }else{
                // Older saves have a last update but no separate exposure clock.
                double previous=Math.Max(link.Updated,link.LastExposure);
                if(last<=previous)return;
                link.LastExposure=last;
                if(through.HasValue?WordClock.Interval(at,previous)<30:!SoundLink.SeparateExposure(previous,at))return;
            }
            double retained=link.EvidenceAt(bird,at);
            link.Strength=retained+(1-retained)*.29*bird.Traits.LearningRate;
            link.Updated=at;link.LastExposure=last;
            link.Pairings=Math.Min(1000000000,link.Pairings+1);
            link.Paired(bird,at);
        }
        public static double Affinity(Bird bird, int sound)
        {
            var person = bird.VisiblePerson;
            if(person == null) return 0;
            double own = 0, other = 0;
            foreach(var p in bird.People) {
                var link = p.SoundLinks.FirstOrDefault(x => x.Number == sound);
                if(link == null) continue;
                if(p == person) own = link.Evidence(bird);
                else other = Math.Max(other, link.Evidence(bird));
            }
            return own * (1 - .7 * other);
        }
    }

    // A response is an audible exchange while the same recognised person is still in view.
    public sealed class CallObservation
    {
        Person partner;
        DateTime deadline;
        public void Start(Person person, DateTime now) {partner = person; deadline = now.AddSeconds(8);}
        public void Update(Person person, DateTime now, bool heard)
        {
            if(partner == null) return;
            if(person != partner) {partner = null; return;}
            bool expired = now > deadline;
            if(!heard && !expired) return;
            partner.Answers = partner.Answers * .88 + (heard && !expired ? 1 : 0);
            partner.Opportunities = partner.Opportunities * .88 + 1;
            partner = null;
        }
        public void Clear() {partner = null;}
    }

    // Only learned expectations persist. A stimulus, a search location and current attention
    // are observations from this waking session and cannot be reconstructed while offline.
    public sealed class WorkingMemory
    {
        internal readonly VisualRecall Recall=new VisualRecall();
        internal readonly SpeakerBinding Speaker=new SpeakerBinding();
        internal readonly SomaticState BodySense=new SomaticState();
        internal readonly PlantarSense Soles=new PlantarSense();
        internal readonly NeckAfferents Neck=new NeckAfferents();
        internal readonly HockAfferents[] Hocks={HockAfferents.Integrated(),HockAfferents.Integrated()};
        internal readonly HockReturn ReturningLoad=new HockReturn();
        internal readonly PadOnset PadTouch=PadOnset.Integrated();
        internal readonly BillSense Bill=new BillSense();
        internal readonly TouchSense Touch=new TouchSense();
        internal readonly SensoryTrace Sequence=new SensoryTrace();
        internal void ObserveSenses(Bird bird,bool continuous,bool sound,bool ownVoice=false,bool pointer=true,
            FaceObservation? view=null,double? pointerClock=null){
            BodySense.Sample(bird,bird.ObservationTime,continuous,pointer,view,pointerClock);
            if(!continuous||!pointer||bird.Paused||bird.Action==Act.Uyuyor||!bird.Vitals.Alive){
                Sequence.Clear();return;
            }
            if(ownVoice){Sequence.OwnVoice(bird.ObservationTime);return;}
            int active=Touch.Activity;
            if(bird.PersonSeen)active|=1<<SensoryCircuit.Face;
            if(sound)active|=1<<SensoryCircuit.Sound;
            Sequence.Sample(bird.Mind.Senses,bird.ObservationTime,active,bird.Traits.LearningRate);
        }
        internal readonly PeerAttention Flock=new PeerAttention();
        internal readonly SocialAttention SocialFocus=new SocialAttention();
        internal readonly LanguageScenes Language=new LanguageScenes();
        bool sleeping;
        Motif cue;
        sealed class SoundTrace
        {
            public Motif Sound;
            public CueTrial Neural;
            public double At, Until;
        }
        readonly List<SoundTrace> sounds=new List<SoundTrace>(4);
        readonly List<Motif> candidates=new List<Motif>(4);
        internal Motif Candidate(double captured,byte[] code,out List<Motif> tied)
        {
            var best=Acoustics.Closest(candidates,code,out tied);
            if(best!=null||tied!=null)return best;
            if(candidates.Count==4)candidates.Remove(candidates.OrderBy(m=>m.Last).First());
            best=new Motif{First=captured,Last=captured,Template=(byte[])code.Clone()};
            candidates.Add(best);return best;
        }
        internal void Promoted(Motif motif){candidates.Remove(motif);}
        double heardAt = -100, strength, lostAt = -100;
        struct SoundPulse {public double At,Strength;}
        readonly List<SoundPulse> previousPulses=new List<SoundPulse>();
        double screenX, screenY;
        public double ScreenX {get {return screenX;}}
        public double ScreenY {get {return screenY;}}
        public void LocateScreen(double horizontal, double vertical)
        {
            screenX = Math.Max(-1, Math.Min(1, horizontal));
            screenY = Math.Max(-1, Math.Min(1, vertical));
        }
        public void Clear()
        {
            Touch.Clear();Sequence.Clear();Recall.Clear();Speaker.Clear();BodySense.Clear();Soles.Clear();Neck.Clear();Bill.Clear();
            foreach(var joint in Hocks)joint.Clear();
            ReturningLoad.Clear();
            PadTouch.Clear();
            SocialFocus.Clear();Flock.Clear();Language.Clear();candidates.Clear();sounds.Clear();previousPulses.Clear();cue = null; strength = 0; heardAt = lostAt = Double.NegativeInfinity;
        }
        public void Tick(Bird bird,bool deferLanguage=false)
        {
            if(bird.Action == Act.Uyuyor) {
                if(!sleeping)Clear();sleeping=true;
                return;
            }
            sleeping=false;Recall.Fade(bird);
            if(!deferLanguage)Language.Tick(bird);
            SocialFocus.Sample(bird);
            double now=bird.ObservationTime;
            for(int i=sounds.Count-1;i>=0;i--){
                var trace=sounds[i];
                if(now<=trace.Until)continue;
                double retain=1-.17*bird.Traits.LearningRate;
                trace.Sound.FoodExpectation*=retain;trace.Sound.WaterExpectation*=retain;
                if(trace.Neural!=null)trace.Neural.Complete(-1,0);
                if(cue==trace.Sound)cue=null;
                sounds.RemoveAt(i);
            }
        }
        public void Hear(Bird bird, Motif sound)
        {Hear(bird,sound,bird.ObservationTime);}
        static double HabituationAt(Bird bird,Motif sound,double captured){
            return sound.Habituation*Math.Exp(-Math.Max(0,captured-sound.Last)/(90*bird.Traits.Retention));
        }
        void HearPulse(double captured,double habituated,Motif source){
            if(strength>0&&heardAt<captured){
                previousPulses.Add(new SoundPulse{At=heardAt,Strength=strength});
                // The body integrator also reads the preceding second. Keep
                // the last pulse before that boundary and any newer ones.
                while(previousPulses.Count>1&&previousPulses[1].At<=captured-1)previousPulses.RemoveAt(0);
            }
            strength = 1 - .86 * habituated;
            heardAt = captured;
            cue=source;
        }
        internal void HearUnresolved(Bird bird,List<Motif> matches,double captured){
            Tick(bird);
            HearPulse(captured,matches.Average(sound=>HabituationAt(bird,sound,captured)),null);
        }
        internal void Hear(Bird bird,Motif sound,double captured)
        {
            Tick(bird);
            if(bird.Paused||bird.Action==Act.Uyuyor)return;
            double habituated=HabituationAt(bird,sound,captured);
            HearPulse(captured,habituated,sound);
            sound.Habituation=habituated+.33*(1-habituated);
            // A sustained sound is one opportunity. Several different sounds can precede
            // one event; hearing another sound does not erase the earlier evidence.
            if(sounds.Exists(x=>x.Sound==sound))return;
            if(sounds.Count==4)sounds.RemoveAt(0);
            var trace=new SoundTrace{Sound=sound,At=captured,Until=captured+14*bird.Traits.Retention};
            var worker=bird.Mind.Vision.Worker;
            if(sound.Number>0&&worker!=null&&worker.Ready){
                if(sound.Association==null)sound.Association=new NeuralCue();
                trace.Neural=new CueTrial(worker,sound.Association,bird);
            }
            sounds.Add(trace);
        }
        public void Refilled(Bird bird, Place bowl)
        {
            Tick(bird);
            if(sounds.Count==0||bird.Paused||bird.Action==Act.Uyuyor)return;
            // A familiar cue can already account for the outcome. Only the remaining
            // prediction error is shared among the cues present when that outcome occurs.
            double foodError=bowl==Place.Yemlik?1:0,waterError=bowl==Place.Suluk?1:0;
            foreach(var trace in sounds){
                foodError-=trace.Sound.FoodExpectation;
                waterError-=trace.Sound.WaterExpectation;
            }
            foreach(var trace in sounds){
                double recency=1-.55*Life.Unit((bird.ObservationTime-trace.At)/(trace.Until-trace.At));
                double rate=.25*bird.Traits.LearningRate*recency/sounds.Count;
                trace.Sound.FoodExpectation=Life.Unit(trace.Sound.FoodExpectation+rate*foodError);
                trace.Sound.WaterExpectation=Life.Unit(trace.Sound.WaterExpectation+rate*waterError);
                if(trace.Neural!=null&&bird.ObservationTime>trace.At&&(bowl==Place.Yemlik||bowl==Place.Suluk))
                    trace.Neural.Complete(bowl==Place.Yemlik?0:1,recency/sounds.Count);
            }
            sounds.Clear();cue=null;
        }
        public double Alert(double time)
        {
            return Math.Max(Language.Alert(time),PatternAlert(time));
        }
        internal double PatternAlert(double time){
            if(time>=heardAt)return strength*Math.Exp(-(time-heardAt)/1.15);
            for(int i=previousPulses.Count-1;i>=0;i--){
                var previous=previousPulses[i];
                if(time>=previous.At)return previous.Strength*Math.Exp(-(time-previous.At)/1.15);
            }
            return 0;
        }
        internal double Salience(double time){
            // Touch can enter deliberation without imitating a sound in the gaze motor.
            return Sequence.Salience(Alert(time),Touch,time);
        }
        internal double PersonSoundInterest(Bird bird,double now){
            return cue!=null&&cue.Number>0?strength*Math.Exp(-Math.Max(0,now-heardAt)/3)*SocialLearning.Affinity(bird,cue.Number):0;
        }
        public Place? ExpectedPlace(double time)
        {
            return Language.Expected(time)??ExpectedBowl(time);
        }
        public Place? ExpectedBowl(double time)
        {
            var lexical=Language.Expected(time);
            if(lexical==Place.Yemlik||lexical==Place.Suluk)return lexical;
            double food=0,water=0;
            foreach(var trace in sounds)if(time>=trace.At&&time<=trace.Until){
                food+=trace.Sound.FoodExpectation*(1+(trace.Neural==null?0:.12*trace.Neural.Estimate(0)));
                water+=trace.Sound.WaterExpectation*(1+(trace.Neural==null?0:.12*trace.Neural.Estimate(1)));
            }
            food=Life.Unit(food);water=Life.Unit(water);
            if(Math.Abs(food-water)<.22||Math.Max(food,water)<.45)return null;
            return food>water?Place.Yemlik:Place.Suluk;
        }
        public void ScreenChanged(Bird bird, bool visible)
        {
            lostAt = visible || bird.Action == Act.Uyuyor ? Double.NegativeInfinity : bird.Time;

        }
        internal void ScreenUnavailable(Bird bird)
        {
            Flock.Clear();bird.ScreenBird=false;lostAt=Double.NegativeInfinity;
            bird.Room.LoseSight();Language.LoseScreenContext();
        }
        public double Search(Bird bird, double time)
        {
            if(bird.ScreenBird || bird.Action == Act.Uyuyor) return 0;
            if(time - lostAt > 10) return 0;
            return Life.Unit(1 - Math.Max(0, time - lostAt) / (7.5 * bird.Traits.Retention));
        }
    }
}
