using System;
using System.Collections.Generic;

namespace Tunek
{
    // One session, no saved vocabulary, speech, images or links to a motor.
    // Ask whether a detector class missing at decode becomes confirmed later.
    internal sealed class SightForecast
    {
        const int Kinds=LanguageMemory.Dimensions-LanguageMemory.ObjectStart;
        // Four outcomes per key form a short comparison. Never remove an
        // observation from the original full-session word or class counts.
        struct Recent
        {
            byte bits;
            internal byte Size,Hits;
            internal double Probability {get{return (1.0+Hits)/(2.0+Size);}}
            internal void Add(bool hit){
                if(Size==4)Hits=(byte)(Hits-(bits>>3));
                else Size++;
                if(hit)Hits++;
                bits=(byte)(((bits<<1)&15)|(hit?1:0));
            }
            internal void Add(bool hit,ref Counts pool){
                pool.Trials-=Size;pool.Hits-=Hits;
                Add(hit);
                pool.Trials+=Size;pool.Hits+=Hits;
            }
        }
        struct History
        {
            internal Counts Total,Local,PreviousLocal;
            internal long Run,PreviousRun;
            internal Recent Tail;
            internal Conditional Occurrence,Timing;
        }
        struct Prediction
        {
            internal bool Valid;
            internal double WithKey,WithoutKey;
        }
        // Keep the current and preceding run of one opening class per target.
        // A word can miss a whole run, so identify runs by the first
        // completed trial, even if a previous scene returns.
        struct OpeningRun
        {
            internal int Kind;
            internal long Start;
            internal Counts All;
            internal Prediction BeforeChange(long run,Counts local){
                // Require a contrast both between sounds and between outcomes.
                if(Kind==0||All.Hits==0||All.Hits==All.Trials||Start!=run||
                    local.Trials==All.Trials)return default(Prediction);
                return new Prediction{Valid=true,WithKey=local.Probability,WithoutKey=All.Probability};
            }
            internal void Add(int kind,long index,bool hit,ref History h){
                if(kind!=Kind){
                    Kind=kind;Start=index;All=default(Counts);
                }
                if(h.Run!=Start){
                    // Rotate only the word heard here. Compare both stamps
                    // later to exclude words absent for a whole intervening run.
                    h.PreviousRun=h.Run;h.PreviousLocal=h.Local;
                    h.Run=Start;h.Local=default(Counts);
                }
                All.Add(hit);h.Local.Add(hit);
            }
        }
        struct Conditional
        {
            // Each key retains its own four outcomes per ordered context.
            // No array or context string is allocated per observation.
            Recent mm,mh,hm,hh;
            internal Prediction Compare(int pair,Counts[] matched,int k){
                if(pair<0)return default(Prediction);
                var specific=pair==0?mm:pair==1?mh:pair==2?hm:hh;
                var shared=matched[4*k+pair];
                if(specific.Size==0||specific.Size==shared.Trials)return default(Prediction);
                return new Prediction{Valid=true,WithKey=specific.Probability,WithoutKey=shared.Probability};
            }
            internal void Add(bool hit,int pair,Counts[] matched,int k){
                int i=k*4+pair;
                switch(pair){
                    case 0:mm.Add(hit,ref matched[i]);break;
                    case 1:mh.Add(hit,ref matched[i]);break;
                    case 2:hm.Add(hit,ref matched[i]);break;
                    case 3:hh.Add(hit,ref matched[i]);break;
                }
            }
        }
        struct Pair
        {
            internal bool? Older,Last;
            internal void Add(bool hit){Older=Last;Last=hit;}
            internal void Break(){Older=Last=null;}
            internal int Context {
                get{return !Older.HasValue||!Last.HasValue?-1:(Older.Value?2:0)+(Last.Value?1:0);}
            }
        }
        struct Sequence
        {
            internal Pair Outcomes,Timings;
            internal Recent AfterHit,AfterMiss;
            Recent missMiss,missHit,hitMiss,hitHit;
            bool? Older {get{return Outcomes.Older;}}
            internal bool? Last {get{return Outcomes.Last;}}
            internal void Break(){Outcomes.Break();Timings.Break();}
            internal double PairProbability {
                get{
                    if(Older==true)return Last==true?hitHit.Probability:hitMiss.Probability;
                    return Last==true?missHit.Probability:missMiss.Probability;
                }
            }
            internal double Probability {get{return Last==true?AfterHit.Probability:AfterMiss.Probability;}}
            internal void Add(bool hit){
                // The two predecessors must come from one uninterrupted run.
                // Keep learned transitions across a gap, never a partial key.
                if(Older==true){
                    if(Last==true)hitHit.Add(hit);else hitMiss.Add(hit);
                }else if(Older==false){
                    if(Last==true)missHit.Add(hit);else missMiss.Add(hit);
                }
                if(Last==true)AfterHit.Add(hit);
                if(Last==false)AfterMiss.Add(hit);
                Outcomes.Add(hit);
            }
        }
        struct Counts
        {
            internal long Trials,Hits;
            internal double Probability {get{return (1.0+Hits)/(2.0+Trials);}}
            internal void Add(bool hit){Trials++;if(hit)Hits++;}
        }
        struct Candidate
        {
            internal bool Exclude,Seen,Previous,EverSeen,Confirmed,Test;
            internal double Pooled,Word;
            internal bool Compare,ComparePair;
            internal Prediction Occurrence,Timing,Change,Earlier,Recalled,Transfer;
            internal bool? Early;
            internal double? LostAt;
            internal RoomItem Remaining;
            internal double ShortPool,ShortWord,PreviousOutcome,PreviousPair;
        }
        // Keep only the last completed run for each opening class. Omit
        // targets without a contrast. The keys are session-local integers.
        sealed class Episode {
            internal double Pool;
            internal readonly Dictionary<int,Prediction> ByWord=new Dictionary<int,Prediction>();
        }
        readonly Dictionary<int,Episode>[] scenes=new Dictionary<int,Episode>[Kinds];
        readonly HashSet<int> runWords=new HashSet<int>();
        int lastOpening;
        void EndRun(int k,int next){
            var old=runs[k];
            if(old.Kind==next)return;
            // Never fall back to an older encounter with the same class if
            // the new encounter lacks that word or has no usable contrast.
            var store=scenes[k];
            if(store!=null)store.Remove(next);
            if(old.Kind==0||old.All.Hits==0||old.All.Hits==old.All.Trials||runWords.Count<2)return;
            Episode saved=null;
            foreach(int key in runWords){
                var h=learned[key][k];
                var prediction=old.BeforeChange(h.Run,h.Local);
                if(!prediction.Valid)continue;
                if(saved==null)saved=new Episode{Pool=old.All.Probability};
                saved.ByWord.Add(key,prediction);
            }
            if(saved==null)return;
            if(store==null)scenes[k]=store=new Dictionary<int,Episode>();
            store[old.Kind]=saved;
        }
        // A familiar sound and a familiar opening, combined for the first
        // time in a completed observation. Keep no media or persistent keys.
        readonly HashSet<long> combinations=new HashSet<long>();
        long Combination(int opening){return ((long)word<<32)|(uint)opening;}
        // Compare a stable association with one possible change at an
        // unknown time. Prior mass 1/2 for no change and 1/(2k(k+1))
        // for the first and only change after window k. The surviving
        // probability of switching at k is therefore 1/(k+1)^2.
        struct OneChange {
            double beforeSound,beforeScene,afterSound,afterScene;
            bool started;
            static double LogSum(double x,double y){
                if(double.IsNegativeInfinity(x))return y;
                if(double.IsNegativeInfinity(y))return x;
                return Math.Max(x,y)+Math.Log(1+Math.Exp(-Math.Abs(x-y)));
            }
            internal double Weight {
                get{
                    if(!started)return .5;
                    double a=LogSum(beforeSound,afterSound);
                    double b=LogSum(beforeScene,afterScene);
                    return Math.Exp(a-LogSum(a,b));
                }
            }
            internal void Update(long k,double logRatio){
                if(!started){
                    afterSound=afterScene=double.NegativeInfinity;
                    started=true;
                }
                // Likelihoods relative to the scene alone. Use the same
                // evidence for all paths, then distribute the two switches.
                double h=1/(k+1.0)/(k+1.0);
                double a=beforeSound+logRatio,b=beforeScene;
                afterSound=LogSum(afterSound+logRatio,b+Math.Log(h));
                afterScene=LogSum(afterScene,a+Math.Log(h));
                beforeSound=a+Math.Log(1-h);beforeScene=b+Math.Log(1-h);
                double scale=Math.Max(Math.Max(beforeSound,beforeScene),Math.Max(afterSound,afterScene));
                beforeSound-=scale;beforeScene-=scale;afterSound-=scale;afterScene-=scale;
            }
        }
        internal struct FirstPair {
            internal long Windows,IncompleteWindows,UnresolvedTargets;
            // Mean transfer loss minus scene loss across all eligible windows.
            // For an unresolved target both predictions face the same unknown
            // outcome. Bound their paired difference, not two unrelated losses.
            internal double MinDifference,MaxDifference;
            internal void Coverage(int targets,int unknown,double low,double high){
                long count=Windows+IncompleteWindows+1;
                if(unknown>0){IncompleteWindows++;UnresolvedTargets+=unknown;}
                MinDifference+=(low/targets-MinDifference)/count;
                MaxDifference+=(high/targets-MaxDifference)/count;
            }
            internal double TransferError,SceneError,SoundError,RecentError;
            int n;
            double combined,scene,sound,recent;
            // Compare transfer against the returning scene alone. Retain the
            // log ratio even when converting to a probability rounds to 0 or 1.
            double evidence,difference,weighted,equal,changeLoss;
            OneChange change;
            internal double LastChangingWeight,LastChangingLoss,ChangingError;
            internal double NextChangingWeight {get{return change.Weight;}}
            internal double LastWeight,LastLoss,AdaptiveError,EqualError;
            internal double NextWeight {
                get{
                    double small=Math.Exp(-Math.Abs(evidence));
                    return evidence>=0?1/(1+small):small/(1+small);
                }
            }
            static double LogScore(double p,bool hit){
                return Math.Log(Math.Max(double.Epsilon,hit?p:1-p));
            }
            internal void Observe(double estimate,double prior,double lastSound,double lastPool,bool hit){
                if(n==0){LastWeight=NextWeight;LastChangingWeight=NextChangingWeight;}
                changeLoss+=Loss(prior+LastChangingWeight*(estimate-prior),hit);
                weighted+=Loss(prior+LastWeight*(estimate-prior),hit);
                equal+=Loss((estimate+prior)*.5,hit);
                difference+=LogScore(estimate,hit)-LogScore(prior,hit);
                combined+=Loss(estimate,hit);scene+=Loss(prior,hit);
                sound+=Loss(lastSound,hit);recent+=Loss(lastPool,hit);n++;
            }
            internal void Complete(){
                if(n==0)return;
                Windows++;
                TransferError+=(combined/n-TransferError)/Windows;
                SceneError+=(scene/n-SceneError)/Windows;
                SoundError+=(sound/n-SoundError)/Windows;
                RecentError+=(recent/n-RecentError)/Windows;
                LastLoss=weighted/n;
                AdaptiveError+=(LastLoss-AdaptiveError)/Windows;
                EqualError+=(equal/n-EqualError)/Windows;
                // Correlated targets in one view share one update. No observed
                // outcome can change another target's forecast in this view.
                LastChangingLoss=changeLoss/n;
                ChangingError+=(LastChangingLoss-ChangingError)/Windows;
                change.Update(Windows,difference/n);
                changeLoss=0;
                evidence+=difference/n;
                weighted=equal=difference=0;
                n=0;combined=scene=sound=recent=0;
            }
        }
        internal FirstPair Transfer;
        // Transfer the sound's odds ratio within the most recent scene
        // to the pooled odds in the earlier scene. All inputs are smoothed.
        static double Adjust(double a,Prediction b){
            double yes=a*b.WithKey*(1-b.WithoutKey);
            double no=(1-a)*(1-b.WithKey)*b.WithoutKey;
            return yes/(yes+no);
        }
        void FreezeRecall(){
            int opening=Active?SingleOpening():0;
            bool novel=opening!=0&&!combinations.Contains(Combination(opening));
            for(int k=1;k<Kinds;k++){
                pending[k].Recalled=default(Prediction);
                pending[k].Transfer=default(Prediction);
                if(opening==0||!pending[k].Change.Valid||opening==runs[k].Kind||scenes[k]==null)continue;
                Episode saved;
                if(!scenes[k].TryGetValue(opening,out saved))continue;
                if(novel){
                    pending[k].Transfer=new Prediction{Valid=true,WithoutKey=saved.Pool,
                        WithKey=Adjust(saved.Pool,pending[k].Change)};
                }else if(opening!=priorRuns[k].Kind)
                    saved.ByWord.TryGetValue(word,out pending[k].Recalled);
            }
        }
        void ForgetOpening(int k){
            runs[k]=priorRuns[k]=default(OpeningRun);scenes[k]=null;
        }
        readonly Counts[] all=new Counts[Kinds];
        readonly Dictionary<int,History[]> learned=new Dictionary<int,History[]>();
        readonly Sequence[] sequence=new Sequence[Kinds];
        readonly OpeningRun[] runs=new OpeningRun[Kinds],priorRuns=new OpeningRun[Kinds];
        readonly Counts[] shortPool=new Counts[Kinds];
        readonly Counts[] matched=new Counts[4*Kinds],timed=new Counts[4*Kinds];
        readonly Candidate[] pending=new Candidate[Kinds];
        double at,through,end,lastEnd=double.NegativeInfinity;
        double timingMiddle,timingEnd;
        bool timingOpen;
        int word,frames;
        internal bool Active {get;private set;}
        internal bool AwaitingOpening {get;private set;}
        internal long Completed {get;private set;}
        internal long Scored {get;private set;}
        internal double PooledError {get;private set;}
        internal double WordError {get;private set;}
        // The three controls always score exactly the same observations.
        internal long Compared {get;private set;}
        internal double ShortPoolError {get;private set;}
        internal double ShortWordError {get;private set;}
        internal double SequenceError {get;private set;}
        // Match all three estimates again on the subset with two predecessors.
        internal long PairCompared {get;private set;}
        internal double PairWordError {get;private set;}
        internal double PairSingleError {get;private set;}
        internal double PairSequenceError {get;private set;}
        // Compare the same bounded history with and without splitting
        // by the sound key, only where both alternatives have evidence.
        internal long MatchedCount {get;private set;}
        internal double WithKeyError {get;private set;}
        internal double WithoutKeyError {get;private set;}
        // Conditional on a confirmed appearance with a resolvable first half.
        internal long EarlyCount {get;private set;}
        internal long LateCount {get;private set;}
        internal long UncertainCount {get;private set;}
        internal long Changes {get;private set;}
        internal double ChangeWordError {get;private set;}
        internal double ChangePoolError {get;private set;}
        internal long Returns {get;private set;}
        internal double ReturningError {get;private set;}
        internal double RecentError {get;private set;}
        internal double ReturningPoolError {get;private set;}
        internal double RecentPoolError {get;private set;}
        // One weight for each return distance. Fit only to earlier
        // outcomes, with a unit penalty for departure from equal weights.
        // Each completed window contributes the mean over its targets.
        internal sealed class ReturnBlend {
            struct Fit {
                double cross,square;
                internal double Cross {get{return cross;}}
                internal double Weight {
                    get{return WithPrior(.5);}
                }
                // Remove the contribution of the current word on the
                // common clock before using other words as a prior.
                internal double Without(Fit part,double decay){
                    double x=cross-decay*part.cross;
                    double z=Math.Max(0,square-decay*part.square);
                    return z==0 ? .5 : Math.Max(0,Math.Min(1,(.5+x)/(1+z)));
                }
                internal double Transfer {
                    get{return Math.Max(0,Math.Min(1,(.03125+cross)/(.0625+square)));}
                }
                internal bool Contrasts {get{return square>1e-24;}}
                // A probability difference of 0.5 spends one unit of
                // evidence time. Smaller differences advance this clock
                // quadratically. Only use with a single target comparison.
                internal void LearnByContrast(Fit trial){
                    if(trial.Contrasts)Learn(trial,1,Math.Pow(.5,trial.square/4));
                }
                internal double SignedWithPrior(double prior){
                    return Math.Max(-1,Math.Min(1,(prior+cross)/(1+square)));
                }
                internal double WithPrior(double prior){
                    return Math.Max(0,Math.Min(1,(prior+cross)/(1+square)));
                }
                internal void Learn(Fit trial,int n,double retain=1){
                    cross=retain*cross+trial.cross/n;square=retain*square+trial.square/n;
                }
                internal void Add(double a,double b,bool hit){
                    double x=a-b;
                    cross+=x*((hit?1:0)-b);square+=x*x;
                }
                internal double Include(double a,double b,bool hit,double w){
                    Add(a,b,hit);
                    return Loss(b+w*(a-b),hit);
                }
            }
            struct Batch {
                internal Fit named,pooled,minimum,maximum;
                internal int missing;
                internal double weight,without;
                internal double oldLoss,lastLoss,equalLoss,blendLoss,poolLoss;
                internal Fit sound;
                internal double soundWeight,recentWeight,soundLoss,recentLoss;
                internal int cue;
                internal double specificWeight,specificLoss;
                internal Fit transfer;
                internal double own,others,split,mix,ownLoss,splitLoss,mixLoss;
                internal double recentMix,recentMixLoss;
                internal double minGap,maxGap,minCueGap,maxCueGap;
                internal bool contrasting;
                internal int n;
            }
            // Evaluate the actual forecast with the word against the
            // matched scene alone. This record never enters the fit or
            // the clock that ages it. A missing target bounds both scores
            // with the same unknown outcome.
            internal struct CueComparison {
                internal long Returns,Unresolved;
                internal double Lower,Upper;
                internal int Order {get{return Upper< -1e-12?-1:Lower>1e-12?1:0;}}
            }
            readonly Dictionary<int,CueComparison> comparisons=new Dictionary<int,CueComparison>();
            internal CueComparison Comparison(int cue){
                CueComparison score;comparisons.TryGetValue(cue,out score);return score;
            }
            internal int CueCount {get{return comparisons.Count;}}
            internal int LowerWithCue {get;private set;}
            internal int LowerWithoutCue {get;private set;}
            void CompareCue(Batch b){
                if(b.cue>=0)return;
                var score=Comparison(b.cue);
                int prior=score.Order;
                score.Returns++;
                score.Unresolved+=b.missing;
                score.Lower+=(b.minCueGap/b.n-score.Lower)/score.Returns;
                score.Upper+=(b.maxCueGap/b.n-score.Upper)/score.Returns;
                comparisons[b.cue]=score;
                LowerWithCue+=(score.Order<0?1:0)-(prior<0?1:0);
                LowerWithoutCue+=(score.Order>0?1:0)-(prior>0?1:0);
            }
            // One target may keep its association while another ceases
            // to follow the same sound. Shrink each estimate toward the
            // existing word forecast until the target has its own evidence.
            struct TargetUpdate {
                internal long Key;
                internal Fit Evidence,Comparison;
                internal double Advantage;
                internal double Original,Combined,Outcome;
            }
            // Keep self-products separate. Only pairs of different
            // completed windows can support an opposing association.
            struct TargetHistory {
                Fit fit;
                double self;
                internal void Learn(Fit evidence){
                    self=Retain*Retain*self+evidence.Cross*evidence.Cross;
                    fit.Learn(evidence,1,Retain);
                }
                internal double Signed(double prior,out double coherent){
                    double gain=fit.SignedWithPrior(prior);
                    double total=fit.Cross*fit.Cross;
                    coherent=gain>=0?gain:total>self?gain*(1-self/total):0;
                    return gain;
                }
            }
            readonly Dictionary<long,TargetHistory> byTarget=new Dictionary<long,TargetHistory>();
            // This comparison extends a copy of the complete-window link
            // only after that link has evidence from a partial return.
            readonly Dictionary<long,TargetHistory> extended=new Dictionary<long,TargetHistory>();
            // A partial observation may inform the second prediction but
            // cannot decide how much that prediction should be trusted.
            readonly Dictionary<long,Fit> reliability=new Dictionary<long,Fit>();
            // Parallel estimate. The amount of forgetting depends on the
            // two forecasts, never on which one won the current comparison.
            readonly Dictionary<long,Fit> byContrast=new Dictionary<long,Fit>();
            internal double ContrastShare(int cue,int kind){
                Fit f;byContrast.TryGetValue((long)cue*Kinds+kind,out f);
                return f.Weight;
            }
            internal double LastContrastLoss {get;private set;}
            // Compare the two decay rules on the same later observation.
            // One log odds per sound and detector. Neither rule sees the
            // other rule's fit, and the current result only affects future
            // forecasts. The half-rate is a numerical choice.
            readonly Dictionary<long,double> logOdds=new Dictionary<long,double>();
            internal double ContrastFraction(int cue,int kind){
                double x;logOdds.TryGetValue((long)cue*Kinds+kind,out x);
                double small=Math.Exp(-Math.Abs(x));
                return x<0?small/(1+small):1/(1+small);
            }
            internal double CombinedShare(int cue,int kind){
                double a=EvidenceShare(cue,kind),b=ContrastShare(cue,kind);
                return a+ContrastFraction(cue,kind)*(b-a);
            }
            internal double LastCombinedLoss {get;private set;}
            // How much did the mixture actually add over complete views?
            // Assess each sound and detector separately on later returns.
            readonly Dictionary<long,ForecastCalibration> calibration=new Dictionary<long,ForecastCalibration>();
            internal double PartialShare(int cue,int kind){
                ForecastCalibration fit;
                calibration.TryGetValue((long)cue*Kinds+kind,out fit);
                return fit.Share;
            }
            double calibratedLoss;
            internal double LastCalibratedLoss {get;private set;}
            internal double CalibratedError {get;private set;}
            // Paired comparison on the same later, complete windows. The
            // sign counts refer to whole windows, never individual pixels.
            // Keep a tie in the mean even if the two histories agree.
            internal double CombinedError {get;private set;}
            internal long LowerCombined {get;private set;}
            internal long HigherCombined {get;private set;}
            internal long TiedCombined {get{return Rechecked-LowerCombined-HigherCombined;}}
            double extendedLoss,checkedLoss,halfLoss,contrastLoss,combinedLoss;
            internal long PartialContrasts {get;private set;}
            internal double CheckedError {get;private set;}
            internal double HalfError {get;private set;}
            internal double LastCheckedLoss {get;private set;}
            internal double LastHalfLoss {get;private set;}
            internal double EvidenceShare(int cue,int kind){
                Fit f;reliability.TryGetValue((long)cue*Kinds+kind,out f);
                return f.Weight;
            }
            bool reused;
            internal long PartialUpdates {get;private set;}
            internal int PartialLinks {get{return extended.Count;}}
            internal long Rechecked {get;private set;}
            internal double FullOnlyError {get;private set;}
            internal double WithPartialError {get;private set;}
            internal double LastWithPartialLoss {get;private set;}
            readonly List<TargetUpdate> updates=new List<TargetUpdate>();
            // The usefulness of a separate target weight can differ
            // by word. Freeze its share before seeing any return outcome.
            readonly Dictionary<int,Fit> targetUse=new Dictionary<int,Fit>();
            Fit useEvidence;
            double targetLoss,useLoss,useShare,signedLoss,coherentLoss;
            internal double LastCoherentLoss {get;private set;}
            internal double CoherentError {get;private set;}
            bool opposing;
            internal double LastSignedLoss {get;private set;}
            internal double SignedError {get;private set;}
            internal long OpposingWindows {get;private set;}
            internal double TargetShare(int cue){
                Fit f;targetUse.TryGetValue(cue,out f);return f.Transfer;
            }
            internal double LastShare {get;private set;}
            internal double LastAdaptiveLoss {get;private set;}
            internal double AdaptiveError {get;private set;}
            internal long AdaptiveContrasts {get;private set;}
            internal long TargetWindows {get;private set;}
            internal int TargetLinks {get{return byTarget.Count;}}
            internal double TargetError {get;private set;}
            internal double SharedError {get;private set;}
            internal double LastTargetLoss {get;private set;}
            internal double TargetWeight(int kind){
                return Math.Max(0,SignedTargetWeight(kind));
            }
            // Only observations of this word and target can make the
            // coefficient negative. The common prior is nonnegative.
            // A negative coefficient can oppose either a rise or a fall.
            internal double SignedTargetWeight(int kind){
                double coherent;
                return TargetWeights(kind,out coherent);
            }
            internal double TargetWeights(int kind,out double coherent){
                TargetHistory local;byTarget.TryGetValue((long)pendingBatch.cue*Kinds+kind,out local);
                return local.Signed(TargetPrior,out coherent);
            }
            double TargetPrior {
                get{return pendingBatch.own+pendingBatch.recentMix*(pendingBatch.split-pendingBatch.own);}
            }
            void LearnResolved(int n){
                if(updates.Count+pendingBatch.missing!=n)return;
                bool incomplete=pendingBatch.missing>0;
                // Score the entire later, complete window on both paths
                // before changing either history. Keep ties in the sample.
                if(!incomplete&&reused){
                    Rechecked++;
                    LastWithPartialLoss=extendedLoss/n;
                    LastHalfLoss=halfLoss/n;
                    LastCheckedLoss=checkedLoss/n;
                    LastContrastLoss=contrastLoss/n;
                    LastCombinedLoss=combinedLoss/n;
                    CombinedError+=(LastCombinedLoss-CombinedError)/Rechecked;
                    LastCalibratedLoss=calibratedLoss/n;
                    CalibratedError+=(LastCalibratedLoss-CalibratedError)/Rechecked;
                    double gap=LastCombinedLoss-coherentLoss/n;
                    if(gap< -1e-12)LowerCombined++;
                    else if(gap>1e-12)HigherCombined++;
                    HalfError+=(LastHalfLoss-HalfError)/Rechecked;
                    CheckedError+=(LastCheckedLoss-CheckedError)/Rechecked;
                    FullOnlyError+=(coherentLoss/n-FullOnlyError)/Rechecked;
                    WithPartialError+=(LastWithPartialLoss-WithPartialError)/Rechecked;
                }
                foreach(var u in updates){
                    if(!u.Evidence.Contrasts)continue;
                    TargetHistory local;
                    if(!extended.TryGetValue(u.Key,out local)){
                        if(!incomplete)continue;
                        byTarget.TryGetValue(u.Key,out local);
                    }
                    if(incomplete)PartialUpdates++;
                    else if(u.Comparison.Contrasts){
                        ForecastCalibration fit;
                        calibration.TryGetValue(u.Key,out fit);
                        if(fit.Learn(u.Original,u.Combined,u.Outcome,1))calibration[u.Key]=fit;
                        // This clock belongs to the cue and detector. Only
                        // a complete return with distinct forecasts ticks it.
                        Fit past;reliability.TryGetValue(u.Key,out past);
                        past.Learn(u.Comparison,1,TransferRetention);
                        reliability[u.Key]=past;PartialContrasts++;
                        Fit scaled;byContrast.TryGetValue(u.Key,out scaled);
                        scaled.LearnByContrast(u.Comparison);
                        byContrast[u.Key]=scaled;
                        if(u.Advantage!=0){
                            double x;logOdds.TryGetValue(u.Key,out x);
                            logOdds[u.Key]=x+.5*u.Advantage;
                        }
                    }
                    local.Learn(u.Evidence);
                    extended[u.Key]=local;
                }
            }
            void LearnTargets(int n){
                if(updates.Count!=n)return;
                LastTargetLoss=targetLoss/n;
                TargetWindows++;
                LastCoherentLoss=coherentLoss/n;
                CoherentError+=(LastCoherentLoss-CoherentError)/TargetWindows;
                LastSignedLoss=signedLoss/n;
                SignedError+=(LastSignedLoss-SignedError)/TargetWindows;
                if(opposing)OpposingWindows++;
                TargetError+=(LastTargetLoss-TargetError)/TargetWindows;
                SharedError+=(pendingBatch.recentMixLoss/n-SharedError)/TargetWindows;
                LastShare=useShare;LastAdaptiveLoss=useLoss/n;
                AdaptiveError+=(LastAdaptiveLoss-AdaptiveError)/TargetWindows;
                if(useEvidence.Contrasts){
                    // One update per informative window. More visible
                    // targets give more terms in the mean, not more time.
                    Fit f;targetUse.TryGetValue(pendingBatch.cue,out f);
                    f.Learn(useEvidence,n,TransferRetention);
                    targetUse[pendingBatch.cue]=f;AdaptiveContrasts++;
                }
                foreach(var u in updates){
                    // Identical predictions contain no information about
                    // the weight. Age this link only on its own contrasts.
                    if(!u.Evidence.Contrasts)continue;
                    TargetHistory local;byTarget.TryGetValue(u.Key,out local);
                    local.Learn(u.Evidence);byTarget[u.Key]=local;
                }
            }
            Batch pendingBatch;
            Fit named,pooled;
            // Learn whether the word improves a return forecast over a
            // matched scene-only forecast. Keep its weight independent
            // of how the old and intervening scenes were combined.
            Fit sound,recentSound;
            // Each cue has its own clock. Start from the recent pooled fit
            // until the cue has provided its own contrasting predictions.
            struct CueHistory {
                internal Fit own,common;
                internal long last;
            }
            readonly Dictionary<int,CueHistory> byCue=new Dictionary<int,CueHistory>();
            Fit transfer,recentTransfer;
            static readonly double TransferRetention=Math.Pow(.5,1.0/16);
            internal double LastRecentTransfer {get;private set;}
            internal double LastRecentTransferLoss {get;private set;}
            internal double RecentTransferError {get;private set;}
            internal long Contrasts {get;private set;}
            // Paired score of the issued forecasts, recent minus cumulative.
            // These bounds include partial windows but never feed the fits.
            internal double MinClockGap {get;private set;}
            internal double MaxClockGap {get;private set;}
            internal double CueWeight(int cue){
                CueHistory local;
                return byCue.TryGetValue(cue,out local)?local.own.WithPrior(recentSound.Weight):recentSound.Weight;
            }
            internal double LastOwn {get;private set;}
            internal double LastOthers {get;private set;}
            internal double LastSplit {get;private set;}
            internal double LastTransfer {get;private set;}
            internal double LastTransferLoss {get;private set;}
            internal double OwnError {get;private set;}
            internal double SplitError {get;private set;}
            internal double TransferError {get;private set;}
            internal double LastCueWeight {get;private set;}
            internal double LastCueLoss {get;private set;}
            internal double CueError {get;private set;}
            static readonly double Retain=Math.Pow(.5,.25);
            internal double NextSoundWeight {get{return sound.Weight;}}
            internal double NextRecentWeight {get{return recentSound.Weight;}}
            internal double LastSoundWeight {get;private set;}
            internal double LastRecentWeight {get;private set;}
            internal double LastSoundLoss {get;private set;}
            internal double LastRecentLoss {get;private set;}
            internal double SoundError {get;private set;}
            internal double RecentSoundError {get;private set;}
            internal long Windows {get;private set;}
            internal long IncompleteWindows {get;private set;}
            internal long UnresolvedTargets {get;private set;}
            internal double LastIncompleteMin {get;private set;}
            internal double LastIncompleteMax {get;private set;}
            internal double NextWeight {get{return named.Weight;}}
            internal double LastWeight {get;private set;}
            internal double LastLoss {get;private set;}
            internal double BlendError {get;private set;}
            internal double PoolError {get;private set;}
            internal double EqualError {get;private set;}
            internal double OldError {get;private set;}
            internal double LatestError {get;private set;}
            internal void Begin(int cue=0){
                extendedLoss=checkedLoss=halfLoss=contrastLoss=combinedLoss=calibratedLoss=0;reused=false;
                updates.Clear();targetLoss=useLoss=signedLoss=coherentLoss=0;opposing=false;
                useEvidence=default(Fit);useShare=TargetShare(cue);
                CueHistory prior;
                bool known=byCue.TryGetValue(cue,out prior);
                double others=known?recentSound.Without(prior.common,Math.Pow(Retain,Windows-prior.last)):
                    recentSound.Weight;
                pendingBatch=new Batch{cue=cue,specificWeight=CueWeight(cue),
                    own=prior.own.Weight,others=others,split=prior.own.WithPrior(others),mix=transfer.Transfer,
                    recentMix=recentTransfer.Transfer,
                    weight=named.Weight,without=pooled.Weight,
                    soundWeight=sound.Weight,recentWeight=recentSound.Weight};
            }
            internal void Observe(double old,double last,double oldPool,double lastPool,bool? outcome){
                ObserveTarget(0,old,last,oldPool,lastPool,outcome);
            }
            // Called once per distinct eligible detector in a return.
            internal void ObserveTarget(int kind,double old,double last,double oldPool,double lastPool,bool? outcome){
                // The fitted denominator depends only on predictions. For
                // an unknown y, (old-last)*(y-last) is smallest at y=0
                // when old>=last, and at y=1 for the opposite contrast.
                pendingBatch.n++;
                pendingBatch.minimum.Add(old,last,outcome??(old<last));
                pendingBatch.maximum.Add(old,last,outcome??(old>last));
                double word=last+pendingBatch.weight*(old-last);
                double scene=lastPool+pendingBatch.without*(oldPool-lastPool);
                double own=scene+pendingBatch.own*(word-scene);
                double split=scene+pendingBatch.split*(word-scene);
                double p=own+pendingBatch.recentMix*(split-own);
                double q=own+pendingBatch.mix*(split-own);
                // Both predictions face one common outcome. If it is
                // unresolved, take extrema over the two possible outcomes.
                double absent=(p-q)*(p+q),present=(p-q)*(p+q-2);
                pendingBatch.minGap+=outcome.HasValue?(outcome.Value?present:absent):Math.Min(absent,present);
                pendingBatch.maxGap+=outcome.HasValue?(outcome.Value?present:absent):Math.Max(absent,present);
                double no=(p-scene)*(p+scene),yes=(p-scene)*(p+scene-2);
                pendingBatch.minCueGap+=outcome.HasValue?(outcome.Value?yes:no):Math.Min(no,yes);
                pendingBatch.maxCueGap+=outcome.HasValue?(outcome.Value?yes:no):Math.Max(no,yes);
                if(!outcome.HasValue){pendingBatch.missing++;return;}
                bool hit=outcome.Value;
                if(kind>0&&kind<Kinds&&pendingBatch.cue<0){
                    var u=new TargetUpdate{Key=(long)pendingBatch.cue*Kinds+kind};
                    double coherent,gain=TargetWeights(kind,out coherent);
                    double original=Math.Max(0,Math.Min(1,scene+coherent*(word-scene)));
                    coherentLoss+=Loss(original,hit);
                    double individual=scene+Math.Max(0,gain)*(word-scene);
                    double reverse=Math.Max(0,Math.Min(1,scene+gain*(word-scene)));
                    signedLoss+=Loss(reverse,hit);
                    if(Math.Abs(reverse-individual)>1e-12)opposing=true;
                    u.Evidence.Add(word,scene,hit);
                    TargetHistory history;
                    if(u.Evidence.Contrasts&&extended.TryGetValue(u.Key,out history)){
                        history.Signed(TargetPrior,out coherent);
                        reused=true;
                    }
                    double extra=Math.Max(0,Math.Min(1,scene+coherent*(word-scene)));
                    extendedLoss+=Loss(extra,hit);
                    halfLoss+=Loss((original+extra)*.5,hit);
                    double share=extra==original?.5:EvidenceShare(pendingBatch.cue,kind);
                    double standard=u.Comparison.Include(extra,original,hit,share);
                    checkedLoss+=standard;
                    double scaled=extra==original?.5:ContrastShare(pendingBatch.cue,kind);
                    double alternative=Loss(original+scaled*(extra-original),hit);
                    contrastLoss+=alternative;
                    u.Advantage=standard-alternative;
                    double combined=share==scaled?share:share+
                        ContrastFraction(pendingBatch.cue,kind)*(scaled-share);
                    u.Original=original;
                    u.Combined=original+combined*(extra-original);
                    u.Outcome=hit?1:0;
                    combinedLoss+=Loss(u.Combined,hit);
                    ForecastCalibration fit;
                    calibration.TryGetValue(u.Key,out fit);
                    calibratedLoss+=Loss(fit.Predict(original,u.Combined),hit);
                    targetLoss+=Loss(individual,hit);
                    useLoss+=useEvidence.Include(individual,p,hit,useShare);
                    updates.Add(u);
                }
                // No target can update the forecast for another target in
                // the same window. Fit the word-blind comparison separately.
                pendingBatch.oldLoss+=Loss(old,hit);
                pendingBatch.lastLoss+=Loss(last,hit);
                pendingBatch.equalLoss+=Loss((old+last)*.5,hit);
                pendingBatch.blendLoss+=pendingBatch.named.Include(old,last,hit,pendingBatch.weight);
                pendingBatch.poolLoss+=pendingBatch.pooled.Include(oldPool,lastPool,hit,pendingBatch.without);
                pendingBatch.soundLoss+=pendingBatch.sound.Include(word,scene,hit,pendingBatch.soundWeight);
                pendingBatch.recentLoss+=Loss(scene+pendingBatch.recentWeight*(word-scene),hit);
                pendingBatch.specificLoss+=Loss(scene+pendingBatch.specificWeight*(word-scene),hit);
                pendingBatch.ownLoss+=Loss(own,hit);
                pendingBatch.splitLoss+=Loss(split,hit);
                pendingBatch.mixLoss+=pendingBatch.transfer.Include(split,own,hit,pendingBatch.mix);
                pendingBatch.recentMixLoss+=Loss(p,hit);
                // Equal predictions cannot tell the two estimates apart.
                // Do not advance this clock on floating point noise.
                if(Math.Abs(split-own)>1e-12)pendingBatch.contrasting=true;
            }
            internal void Complete(){
                int n=pendingBatch.n;
                if(n==0)return;
                CompareCue(pendingBatch);
                LearnResolved(n);
                long eligible=Windows+IncompleteWindows+1;
                MinClockGap+=(pendingBatch.minGap/n-MinClockGap)/eligible;
                MaxClockGap+=(pendingBatch.maxGap/n-MaxClockGap)/eligible;
                if(pendingBatch.missing>0){
                    // Report what the update could have been on copies of
                    // the earlier fit. Neither fit learns from a subset.
                    Fit low=named,high=named;
                    low.Learn(pendingBatch.minimum,n);high.Learn(pendingBatch.maximum,n);
                    LastIncompleteMin=low.Weight;LastIncompleteMax=high.Weight;
                    IncompleteWindows++;UnresolvedTargets+=pendingBatch.missing;
                    pendingBatch=default(Batch);
                    return;
                }
                Windows++;
                LearnTargets(n);
                LastWeight=pendingBatch.weight;LastLoss=pendingBatch.blendLoss/n;
                OldError+=(pendingBatch.oldLoss/n-OldError)/Windows;
                LatestError+=(pendingBatch.lastLoss/n-LatestError)/Windows;
                BlendError+=(LastLoss-BlendError)/Windows;
                EqualError+=(pendingBatch.equalLoss/n-EqualError)/Windows;
                PoolError+=(pendingBatch.poolLoss/n-PoolError)/Windows;
                LastSoundWeight=pendingBatch.soundWeight;LastRecentWeight=pendingBatch.recentWeight;
                LastSoundLoss=pendingBatch.soundLoss/n;LastRecentLoss=pendingBatch.recentLoss/n;
                SoundError+=(LastSoundLoss-SoundError)/Windows;
                RecentSoundError+=(LastRecentLoss-RecentSoundError)/Windows;
                // All targets together advance the clock once. An incomplete
                // batch returns above, without even ageing the recent fit.
                LastCueWeight=pendingBatch.specificWeight;LastCueLoss=pendingBatch.specificLoss/n;
                CueError+=(LastCueLoss-CueError)/Windows;
                LastOwn=pendingBatch.own;LastOthers=pendingBatch.others;
                LastSplit=pendingBatch.split;LastTransfer=pendingBatch.mix;
                LastTransferLoss=pendingBatch.mixLoss/n;
                OwnError+=(pendingBatch.ownLoss/n-OwnError)/Windows;
                SplitError+=(pendingBatch.splitLoss/n-SplitError)/Windows;
                TransferError+=(LastTransferLoss-TransferError)/Windows;
                transfer.Learn(pendingBatch.transfer,n);
                LastRecentTransfer=pendingBatch.recentMix;
                LastRecentTransferLoss=pendingBatch.recentMixLoss/n;
                RecentTransferError+=(LastRecentTransferLoss-RecentTransferError)/Windows;
                if(pendingBatch.contrasting){
                    // One completed return, however many targets it held.
                    recentTransfer.Learn(pendingBatch.transfer,n,TransferRetention);
                    Contrasts++;
                }
                if(pendingBatch.cue<0){
                    CueHistory local;
                    byCue.TryGetValue(pendingBatch.cue,out local);
                    local.own.Learn(pendingBatch.sound,n,Retain);
                    // Lazy decay includes intervening returns with other
                    // words. The per-word clock above skips those returns.
                    local.common.Learn(pendingBatch.sound,n,Math.Pow(Retain,Windows-local.last));
                    local.last=Windows;
                    byCue[pendingBatch.cue]=local;
                }
                sound.Learn(pendingBatch.sound,n);
                recentSound.Learn(pendingBatch.sound,n,Retain);
                named.Learn(pendingBatch.named,n);
                pooled.Learn(pendingBatch.pooled,n);
                pendingBatch=default(Batch);
            }
        }
        internal ReturnBlend DirectBlend=new ReturnBlend(),DistantBlend=new ReturnBlend();
        internal long DistantReturns {get;private set;}
        internal double RecallError {get;private set;}
        internal double RecallPoolError {get;private set;}
        internal double InterveningError {get;private set;}
        internal double InterveningPoolError {get;private set;}
        internal long TimedCount {get;private set;}
        internal double TimedWithKeyError {get;private set;}
        internal double TimedWithoutKeyError {get;private set;}
        internal long Trials(int kind){return all[kind].Trials;}
        internal long Hits(int kind){return all[kind].Hits;}
        // The camera watermark can trail a completed acoustic window.
        // DeliveryLimit is shorter than Window, so at most one independent
        // successor can start in that tail. Never retain a frame or audio.
        struct Successor {
            internal int Number;
            internal double Clip,AcousticEnd,Decoded;
        }
        Successor following;
        // A broken observation contributes no counts, but its final
        // capture cannot become the opening of a later independent sound.
        double failedEnd=double.NegativeInfinity;
        internal void Interrupt(){
            following=default(Successor);
            BreakSequence();
            failedEnd=double.NegativeInfinity;
        }
        void BreakSequence(){
            if(Active)failedEnd=end;
            for(int k=1;k<Kinds;k++)sequence[k].Break();
            Array.Clear(runs,0,runs.Length);Array.Clear(priorRuns,0,priorRuns.Length);
            Array.Clear(scenes,0,scenes.Length);runWords.Clear();lastOpening=0;
            CloseWindow();
        }
        void CloseWindow(){
            Active=AwaitingOpening=false;word=frames=0;
            Array.Clear(pending,0,pending.Length);
        }
        internal void Clear(){
            Interrupt();
            Array.Clear(sequence,0,sequence.Length);Array.Clear(shortPool,0,shortPool.Length);
            Compared=0;ShortPoolError=ShortWordError=SequenceError=0;
            PairCompared=0;PairWordError=PairSingleError=PairSequenceError=0;
            Array.Clear(matched,0,matched.Length);Array.Clear(timed,0,timed.Length);
            EarlyCount=LateCount=UncertainCount=TimedCount=0;
            TimedWithKeyError=TimedWithoutKeyError=0;
            MatchedCount=0;WithKeyError=WithoutKeyError=0;
            learned.Clear();Array.Clear(all,0,all.Length);
            combinations.Clear();Transfer=default(FirstPair);
            Completed=Scored=0;PooledError=WordError=0;
            Changes=Returns=0;ChangeWordError=ChangePoolError=ReturningError=RecentError=0;
            ReturningPoolError=RecentPoolError=0;
            DistantReturns=0;RecallError=RecallPoolError=InterveningError=InterveningPoolError=0;
            DirectBlend=new ReturnBlend();DistantBlend=new ReturnBlend();
            lastEnd=double.NegativeInfinity;
        }
        internal void Start(int number,double clipStart,double acousticEnd,double decoded,double capture,IEnumerable<int> visible){
            // Freeze the sound forecast now. A frame taken before decode can
            // still be in transit. A clear empty field is evidence. Missing
            // and unresolved fields leave the opening undecided.
            if(number>=0||!SensoryTrace.Finite(decoded)||!(clipStart>=0&&clipStart<=decoded)||
                VisualClock.By(clipStart,lastEnd)||!(capture>=0&&capture<=decoded||
                    capture==double.NegativeInfinity&&visible==null))return;
            if(AwaitingOpening||Active)Expire(decoded);
            if(AwaitingOpening||VisualClock.By(clipStart,lastEnd))return;
            if(Active){
                if(following.Number==0&&!VisualClock.By(clipStart,end))
                    following=new Successor{Number=number,Clip=clipStart,AcousticEnd=acousticEnd,Decoded=decoded};
                return;
            }
            at=decoded;end=decoded+LanguageScenes.Window;
            // Occurrence stays prospective from decode. Date onset from
            // the sound so that decoder latency cannot move the midpoint.
            timingMiddle=acousticEnd+LanguageScenes.Window*.5;
            timingEnd=acousticEnd+LanguageScenes.Window;
            timingOpen=SensoryTrace.Finite(acousticEnd)&&VisualClock.By(clipStart,acousticEnd)&&
                VisualClock.By(acousticEnd,decoded)&&!VisualClock.By(timingMiddle,decoded);
            word=number;
            DirectBlend.Begin(word);DistantBlend.Begin(word);
            // Match the queued path even if the invalid frame reached us
            // before decode. Do not reserve unused time for a new sound
            // already inside an abandoned interval.
            if(!VisualClock.By(clipStart,failedEnd)&&VisualClock.By(capture,failedEnd))
                SetOpening(failedEnd,false);
            else SetOpening(capture,visible!=null);
            if(Active)foreach(int k in visible)if(k>0&&k<Kinds)pending[k].Exclude=true;
            History[] prior;
            if(!learned.TryGetValue(number,out prior))return;
            // Eligibility and all probabilities are fixed before the outcome.
            for(int k=1;k<Kinds;k++){
                if(all[k].Hits==0||prior[k].Total.Trials==0||prior[k].Total.Trials>=all[k].Trials)continue;
                pending[k].Change=runs[k].BeforeChange(prior[k].Run,prior[k].Local);
                if(pending[k].Change.Valid)
                    pending[k].Earlier=priorRuns[k].BeforeChange(prior[k].PreviousRun,prior[k].PreviousLocal);
                pending[k].Timing=prior[k].Timing.Compare(sequence[k].Timings.Context,timed,k);
                pending[k].Test=true;
                pending[k].Pooled=all[k].Probability;
                pending[k].Word=prior[k].Total.Probability;
                if(!sequence[k].Last.HasValue)continue;
                pending[k].Compare=true;
                pending[k].ShortPool=shortPool[k].Probability;
                pending[k].ShortWord=prior[k].Tail.Probability;
                pending[k].PreviousOutcome=sequence[k].Probability;
                if(!sequence[k].Outcomes.Older.HasValue)continue;
                pending[k].ComparePair=true;
                pending[k].PreviousPair=sequence[k].PairProbability;
                pending[k].Occurrence=prior[k].Occurrence.Compare(sequence[k].Outcomes.Context,matched,k);
            }
            FreezeRecall();
        }
        void SetOpening(double capture,bool clear){
            through=capture;
            Active=clear&&capture>=0&&!VisualClock.By(capture,lastEnd)&&
                VisualClock.By(at,capture+LanguageScenes.SightLifetime);
            AwaitingOpening=!Active;
        }
        // A partial view may discard an unconfirmed track even when
        // both members still have enough visible area. Keep their bounds
        // only until a new capture or the loss of the last member.
        static RoomItem RectangleOnly(RoomItem item){
            return new RoomItem{Class=item.Class,Bounds=item.Bounds};
        }
        internal void RetainBounds(int kind,RoomItem member){
            if(!Active||kind<1||kind>=Kinds||!pending[kind].Previous||pending[kind].Confirmed||
                pending[kind].LostAt.HasValue)return;
            var bounds=RectangleOnly(member);
            if(member.Twins!=null)
                bounds.Twins=new[]{RectangleOnly(member.Twins[0]),RectangleOnly(member.Twins[1])};
            pending[kind].Remaining=bounds;
        }
        internal void Restrict(SpatialFrame frame,double when){
            if(!Active||!SensoryTrace.Finite(when)||when<through)return;
            for(int k=1;k<Kinds;k++){
                var member=pending[k].Remaining;
                if(member==null)continue;
                // Shrink the previous set. A gaze update cannot restore
                // a hidden sibling or supply the second camera detection.
                var visible=EyeRoom.VisiblePart(frame,member);
                if(visible==null)Withdraw(k,when);
                else pending[k].Remaining=visible;
            }
        }
        // A frame sampled before the first interruption may still be
        // in the decoder. Keep that boundary until it can be compared.
        internal void Withdraw(int kind,double when){
            if(!Active||kind<1||kind>=Kinds||!pending[kind].Previous||pending[kind].Confirmed||
                pending[kind].LostAt.HasValue||!SensoryTrace.Finite(when)||when<through)return;
            pending[kind].Remaining=null;
            pending[kind].LostAt=when;
        }
        bool Promote(){
            if(Active||AwaitingOpening||following.Number==0)return false;
            var next=following;
            following=default(Successor);
            // Require a capture strictly after the previous horizon, even
            // if the previous window failed. Keep the original decode clock.
            Start(next.Number,next.Clip,next.AcousticEnd,next.Decoded,end,null);
            return AwaitingOpening;
        }
        internal void Frame(double captured,RoomItem[] items,bool unresolved){
            double boundary=end;
            Accept(captured,items,unresolved);
            if(Promote()&&!VisualClock.By(captured,boundary))
                Accept(captured,items,unresolved);
        }
        void Accept(double captured,RoomItem[] items,bool unresolved){
            if((!Active&&!AwaitingOpening)||!SensoryTrace.Finite(captured)||captured<=through)return;
            if(AwaitingOpening&&through==failedEnd&&VisualClock.By(captured,failedEnd))return;
            // Captures arrive in increasing order and have passed the
            // exclusive camera delay limit. An earlier ambiguity may be
            // superseded only by a newer image taken no later than decode.
            if(VisualClock.By(captured,at)){
                SetOpening(captured,!unresolved&&items!=null);
                for(int k=1;k<Kinds;k++)pending[k].Exclude=false;
                if(Active)foreach(var item in items)if(item.Class>0&&item.Class<Kinds)pending[item.Class].Exclude=true;
                FreezeRecall();
                return;
            }
            if(AwaitingOpening){BreakSequence();return;}
            if(!VisualClock.By(captured,end)){
                Finish();return;
            }
            if(unresolved||items==null||!VisualClock.By(captured,through+LanguageScenes.SightLifetime)){
                BreakSequence();return;
            }
            double before=through;
            through=captured;
            frames++;
            for(int k=1;k<Kinds;k++){
                pending[k].Seen=false;
                pending[k].Remaining=null;
                if(!pending[k].LostAt.HasValue||!VisualClock.By(pending[k].LostAt.Value,captured))continue;
                pending[k].LostAt=null;
                if(pending[k].Confirmed)continue;
                // Retain EverSeen. Separated single views establish
                // neither an absence nor the exact onset of a later pair.
                pending[k].Previous=false;
                pending[k].Early=null;
            }
            foreach(var item in items){
                int k=item.Class;
                if(k<1||k>=Kinds)continue;
                pending[k].Seen=true;
                if(pending[k].Previous&&!pending[k].Confirmed){
                    pending[k].Confirmed=true;
                    if(!VisualClock.By(captured,timingEnd))pending[k].Early=null;
                }
            }
            for(int k=1;k<Kinds;k++){
                // Time the first frame of the first pair, not the later
                // confirmation. A late start needs observed absence at or
                // past the midpoint. A lone earlier sighting leaves the
                // onset unresolved even if another pair confirms the class.
                if(pending[k].Seen&&!pending[k].EverSeen){
                    if(timingOpen){
                        if(VisualClock.By(captured,timingMiddle))pending[k].Early=true;
                        else if(VisualClock.By(timingMiddle,before))pending[k].Early=false;
                    }
                    pending[k].EverSeen=true;
                }
                if(!pending[k].Seen&&!pending[k].Confirmed)pending[k].Early=null;
                pending[k].Previous=pending[k].Seen;
            }
            if(captured>=end)Finish();
        }
        internal void Expire(double now){
            if(Active&&now>=end+LanguageScenes.DeliveryLimit){
                Finish();
                Promote();
            }
            if(AwaitingOpening&&now>=at+LanguageScenes.DeliveryLimit)Interrupt();
        }
        static double Loss(double probability,bool hit){
            double error=probability-(hit?1:0);
            return error*error;
        }
        int SingleOpening(){
            int kind=0;
            for(int k=1;k<Kinds;k++)if(pending[k].Exclude){
                if(kind!=0)return 0;
                kind=k;
            }
            return kind;
        }
        // Freeze the denominator before class-specific exclusions. One
        // unconfirmed glimpse cannot give a different target a bigger vote.
        // Consume this pairing even if its reliability update is withheld.
        void ScoreFirstPair(){
            int n=0,unknown=0;
            double low=0,high=0;
            for(int k=1;k<Kinds;k++){
                var p=pending[k];
                if(p.Exclude||!p.Transfer.Valid)continue;
                n++;
                double a=p.Transfer.WithKey,b=p.Transfer.WithoutKey;
                double diff=Loss(a,p.Confirmed)-Loss(b,p.Confirmed);
                if(p.EverSeen&&!p.Confirmed){
                    double other=Loss(a,true)-Loss(b,true);
                    low+=Math.Min(diff,other);high+=Math.Max(diff,other);unknown++;
                }else{low+=diff;high+=diff;}
            }
            if(n==0)return;
            Transfer.Coverage(n,unknown,low,high);
            if(unknown>0)return;
            for(int k=1;k<Kinds;k++){
                var p=pending[k];
                if(!p.Exclude&&p.Transfer.Valid)Transfer.Observe(p.Transfer.WithKey,p.Transfer.WithoutKey,
                    p.Change.WithKey,p.Change.WithoutKey,p.Confirmed);
            }
            Transfer.Complete();
        }
        // Assign the return from the final opening before dropping any
        // uncertain targets. Each comparison has its own eligible set.
        ReturnBlend ScoreReturn(int k,int opening,Candidate p){
            if(p.Exclude||opening==0||!p.Change.Valid||opening==runs[k].Kind)return null;
            bool direct=p.Earlier.Valid&&opening==priorRuns[k].Kind;
            var old=direct?p.Earlier:p.Recalled;
            if(!old.Valid)return null;
            var blend=direct?DirectBlend:DistantBlend;
            blend.ObserveTarget(k,old.WithKey,p.Change.WithKey,old.WithoutKey,p.Change.WithoutKey,
                p.EverSeen&&!p.Confirmed?(bool?)null:p.Confirmed);
            return blend;
        }
        void CompareChange(int k,int opening,Candidate p,ReturnBlend cohort,ref History h){
            if(opening==0){ForgetOpening(k);return;}
            // The final opening can arrive after decode. Only use it to
            // select the comparison that was frozen before the outcome.
            if(p.Change.Valid&&opening!=runs[k].Kind){
                Changes++;
                ChangeWordError+=(Loss(p.Change.WithKey,p.Confirmed)-ChangeWordError)/Changes;
                ChangePoolError+=(Loss(p.Change.WithoutKey,p.Confirmed)-ChangePoolError)/Changes;
                // Compare with and without the word on the same A-B-A returns.
                // Pooling over all scene changes would mix different outcomes
                // and could misattribute a shift in the target frequency.
                if(cohort==DirectBlend){
                    Returns++;
                    ReturningError+=(Loss(p.Earlier.WithKey,p.Confirmed)-ReturningError)/Returns;
                    RecentError+=(Loss(p.Change.WithKey,p.Confirmed)-RecentError)/Returns;
                    ReturningPoolError+=(Loss(p.Earlier.WithoutKey,p.Confirmed)-ReturningPoolError)/Returns;
                    RecentPoolError+=(Loss(p.Change.WithoutKey,p.Confirmed)-RecentPoolError)/Returns;
                }else if(cohort==DistantBlend){
                    DistantReturns++;
                    RecallError+=(Loss(p.Recalled.WithKey,p.Confirmed)-RecallError)/DistantReturns;
                    RecallPoolError+=(Loss(p.Recalled.WithoutKey,p.Confirmed)-RecallPoolError)/DistantReturns;
                    InterveningError+=(Loss(p.Change.WithKey,p.Confirmed)-InterveningError)/DistantReturns;
                    InterveningPoolError+=(Loss(p.Change.WithoutKey,p.Confirmed)-InterveningPoolError)/DistantReturns;
                }
            }
            EndRun(k,opening);
            if(opening!=runs[k].Kind)priorRuns[k]=runs[k];
            runs[k].Add(opening,Completed+1,p.Confirmed,ref h);
        }
        void Finish(){
            if(frames<2||!VisualClock.By(end,through+LanguageScenes.SightLifetime)){
                BreakSequence();return;
            }
            History[] own;
            if(!learned.TryGetValue(word,out own))learned.Add(word,own=new History[Kinds]);
            int opening=SingleOpening();
            if(opening!=0)ScoreFirstPair();
            for(int k=1;k<Kinds;k++){
                var p=pending[k];
                var cohort=ScoreReturn(k,opening,p);
                if(p.Exclude||p.EverSeen&&!p.Confirmed){
                    sequence[k].Break();
                    ForgetOpening(k);
                    continue;
                }
                CompareChange(k,opening,p,cohort,ref own[k]);
                if(p.Test){
                    Scored++;
                    PooledError+=(Loss(p.Pooled,p.Confirmed)-PooledError)/Scored;
                    WordError+=(Loss(p.Word,p.Confirmed)-WordError)/Scored;
                }
                if(p.Compare){
                    Compared++;
                    ShortPoolError+=(Loss(p.ShortPool,p.Confirmed)-ShortPoolError)/Compared;
                    ShortWordError+=(Loss(p.ShortWord,p.Confirmed)-ShortWordError)/Compared;
                    SequenceError+=(Loss(p.PreviousOutcome,p.Confirmed)-SequenceError)/Compared;
                }
                if(p.ComparePair){
                    PairCompared++;
                    PairWordError+=(Loss(p.ShortWord,p.Confirmed)-PairWordError)/PairCompared;
                    PairSingleError+=(Loss(p.PreviousOutcome,p.Confirmed)-PairSingleError)/PairCompared;
                    PairSequenceError+=(Loss(p.PreviousPair,p.Confirmed)-PairSequenceError)/PairCompared;
                }
                if(p.Occurrence.Valid){
                    MatchedCount++;
                    WithKeyError+=(Loss(p.Occurrence.WithKey,p.Confirmed)-WithKeyError)/MatchedCount;
                    WithoutKeyError+=(Loss(p.Occurrence.WithoutKey,p.Confirmed)-WithoutKeyError)/MatchedCount;
                }
                // A miss still trains occurrence. It has no onset to time.
                if(p.Confirmed&&p.Early.HasValue){
                    bool early=p.Early.Value;
                    if(early)EarlyCount++;else LateCount++;
                    if(p.Timing.Valid){
                        TimedCount++;
                        TimedWithKeyError+=(Loss(p.Timing.WithKey,early)-TimedWithKeyError)/TimedCount;
                        TimedWithoutKeyError+=(Loss(p.Timing.WithoutKey,early)-TimedWithoutKeyError)/TimedCount;
                    }
                    own[k].Timing.Add(early,sequence[k].Timings.Context,timed,k);
                    sequence[k].Timings.Add(early);
                }else{
                    if(p.Confirmed)UncertainCount++;
                    sequence[k].Timings.Break();
                }
                // Read the context before this outcome shifts the sequence.
                own[k].Total.Add(p.Confirmed);own[k].Tail.Add(p.Confirmed,ref shortPool[k]);
                own[k].Occurrence.Add(p.Confirmed,sequence[k].Outcomes.Context,matched,k);
                sequence[k].Add(p.Confirmed);
                all[k].Add(p.Confirmed);
            }
            DirectBlend.Complete();DistantBlend.Complete();
            if(opening!=0)combinations.Add(Combination(opening));
            if(lastOpening!=opening){runWords.Clear();lastOpening=opening;}
            if(opening!=0)runWords.Add(word);
            Completed++;
            lastEnd=end;
            CloseWindow();
        }
    }
}
