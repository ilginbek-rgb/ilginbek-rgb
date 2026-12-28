using System;
using System.Linq;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Windows.Graphics.Imaging;

namespace Tunek
{
    // A transient x-vector for one utterance. No word, waveform or transcript.
    internal sealed class SpeechPrint
    {
        internal const int Size=128;
        internal readonly float[] Cells;
        internal readonly int Frames;
        SpeechPrint(float[] cells,int frames){Cells=cells;Frames=frames;}
        internal static SpeechPrint From(float[] value,int frames){
            if(value==null||value.Length!=Size||frames<50||frames>650)return null;
            double power=FaceModel.Similarity(value,value);
            if(!(power>.001&&power<1e6))return null;
            return new SpeechPrint(FaceModel.Normalize((float[])value.Clone()),frames);
        }
    }

    // One adaptive prototype, encrypted independently of the face template.
    // A cue has no access to the learning path, even after repeated recalls.
    public sealed class SpeakerTrace
    {
        public byte[] ProtectedMean=new byte[0];
        public int Encounters,Recalls,Checks;
        public double Last=-1000,Coherence,Error;
        // A successful independent check belongs to the learned pair. Keep
        // only its time and confidence bound, never the held-out utterance.
        [System.ComponentModel.DefaultValue(-1000.0)] public double VerifiedAt=-1000;
        [System.ComponentModel.DefaultValue(0.0)] public double VerifiedFloor;
        internal float[] Mean;
        internal readonly VoiceConfidence Confidence=new VoiceConfidence();
        float[] competing;
        double challengeAt=-1000;
        // One session-only direction of change for an established pairing.
        // It never participates in recall or in matching an incoming clip.
        float[] shiftDirection;
        double shiftSupport;
        const double ShiftSpan=60;
        internal void ClearShift(){
            if(shiftDirection!=null)Array.Clear(shiftDirection,0,shiftDirection.Length);
            shiftDirection=null;shiftSupport=0;
        }
        internal bool Valid(double now){
            return ProtectedMean!=null&&ProtectedMean.Length<=4096&&Encounters>=0&&Encounters<=1000000000&&
                Recalls>=0&&Recalls<=1000000000&&Checks>=0&&Checks<=Recalls&&
                Last>=-1000&&Last<=now&&Coherence>=0&&Coherence<=1&&Error>=0&&Error<=1&&
                (Encounters==0?ProtectedMean.Length==0&&Recalls==0:ProtectedMean.Length>0&&Last>=0)&&
                (VerifiedAt==-1000&&VerifiedFloor==0||Encounters>=2&&VerifiedAt>=0&&VerifiedAt<=Last&&
                    VerifiedFloor>=.68&&VerifiedFloor<=1);
        }
        internal void ExpireVerification(double now){
            Confidence.Expire(now);
            // A capture may wait up to three seconds for decoding.
            if(now<Last||now-Last>ShiftSpan+3)ClearShift();
            if(VerifiedFloor>0&&(now<VerifiedAt||now-VerifiedAt>900)){
                VerifiedAt=-1000;VerifiedFloor=0;
            }
        }
        internal void Lock(){
            Confidence.Clear();
            ClearVectors();
        }
        void ClearVectors(){
            ClearShift();
            if(Mean!=null)Array.Clear(Mean,0,Mean.Length);
            if(competing!=null)Array.Clear(competing,0,competing.Length);
            Mean=competing=null;challengeAt=-1000;
        }
        internal void Unlock(){
            Lock();if(Encounters==0)return;
            try{
                var bytes=ProtectedData.Unprotect(ProtectedMean,null,DataProtectionScope.CurrentUser);
                try{
                    if(bytes.Length!=SpeechPrint.Size*4)return;
                    var cells=new float[SpeechPrint.Size];Buffer.BlockCopy(bytes,0,cells,0,bytes.Length);
                    if(Math.Abs(FaceModel.Similarity(cells,cells)-1)<.001)Mean=cells;
                }finally{Array.Clear(bytes,0,bytes.Length);}
            }catch(CryptographicException){}
        }
        // Scale the update by how unusual this offset is for this trace.
        // Consistent departures on separately accepted clips regain weight.
        // Opposite directions and returns to the centre break the run.
        double ShiftWeight(float[] sample,double similarity,double at,out float[] direction,out double support){
            direction=null;support=0;
            double gap=(Coherence-similarity)/Math.Max(.03,1-Coherence);
            if(gap<=.25)return 1;
            direction=new float[sample.Length];
            for(int i=0;i<direction.Length;i++)direction[i]=(float)(sample[i]-similarity*Mean[i]);
            FaceModel.Normalize(direction);
            double aligned=shiftDirection!=null&&at-Last<=ShiftSpan?
                Life.Unit(FaceModel.Similarity(shiftDirection,direction))*shiftSupport:0;
            support=Math.Min(4,aligned+1);
            double weight=1/(1+gap*gap);
            // A newly established mean still has very few observations of
            // its own spread. Let the next four encounters earn this veto.
            double maturity=Life.Unit((Encounters-2)/4.0);
            return 1-maturity*(1-weight)*(1-Life.Unit(aligned/3));
        }
        internal void Learn(SpeechPrint voice,double at,double rate){
            if(voice==null||voice.Frames<80||at-Last<25||(Encounters>0&&Mean==null))return;
            double similarity=Mean==null?0:FaceModel.Similarity(Mean,voice.Cells);
            bool provisional=Encounters<3;
            bool competingPair=false;
            if(Mean!=null&&similarity<(provisional?.25:Math.Max(.32,.67*Coherence))){
                // One contaminated first pairing must not lock out the actual
                // speaker forever. Keep a rival hypothesis only in this session.
                if(!provisional)return;
                if(at-challengeAt<25)return;
                if(competing==null||at-challengeAt>900||FaceModel.Similarity(competing,voice.Cells)<.56){
                    competing=(float[])voice.Cells.Clone();challengeAt=at;return;
                }
                competingPair=true;similarity=FaceModel.Similarity(competing,voice.Cells);
            }
            float[] direction=null;
            double support=0;
            double weight=provisional?1:ShiftWeight(voice.Cells,similarity,at,out direction,out support);
            var next=(float[])voice.Cells.Clone();
            double quality=Math.Min(1,voice.Frames/180.0);
            if(competingPair){
                for(int i=0;i<next.Length;i++)next[i]=(float)(.1*Mean[i]+.45*competing[i]+.45*next[i]);
                FaceModel.Normalize(next);
            }else if(Mean!=null){
                double eta=weight*Math.Min(.5,rate*(.55+.45*quality)/(1+Math.Min(11,Encounters)));
                for(int i=0;i<next.Length;i++)next[i]=(float)(Mean[i]+eta*(next[i]-Mean[i]));
                FaceModel.Normalize(next);
            }
            Commit(next,at,similarity,competingPair,weight);
            if(Last==at){shiftDirection=direction;shiftSupport=support;}
            else if(direction!=null)Array.Clear(direction,0,direction.Length);
        }
        // Only the two training episodes enter the new mean. Its independent
        // check is never counted as a pairing, nor folded into the weights.
        internal void Establish(float[] first,float[] second,double at,double floor){
            if(Encounters>=3||at-Last<25||(Encounters>0&&Mean==null))return;
            double match=FaceModel.Similarity(first,second);
            if(!(match>=.68))return;
            var next=new float[SpeechPrint.Size];
            for(int i=0;i<next.Length;i++)next[i]=first[i]+second[i];
            Commit(FaceModel.Normalize(next),at,match,true);
            if(Last==at){VerifiedAt=at;VerifiedFloor=floor;}
        }
        void Commit(float[] next,double at,double similarity,bool competingPair,double weight=1){
            byte[] bytes=new byte[next.Length*4];Buffer.BlockCopy(next,0,bytes,0,bytes.Length);
            try{ProtectedMean=ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser);}
            catch(CryptographicException){Array.Clear(next,0,next.Length);return;}
            finally{Array.Clear(bytes,0,bytes.Length);}
            if(competingPair)Coherence=Life.Unit(similarity);
            else if(Encounters>0)Coherence+=weight*(Life.Unit(similarity)-Coherence)/Math.Min(12,Encounters);
            if(competingPair)Confidence.Clear();
            ClearVectors();Mean=next;Last=at;
            // Count corroborating episodes of the active hypothesis only.
            Encounters=competingPair?2:Math.Min(1000000000,Encounters+1);
        }
        internal double Evidence(SpeechPrint voice,double at,double retention){
            double unused;
            return Evidence(voice,at,retention,out unused);
        }
        double Evidence(SpeechPrint voice,double at,double retention,out double similarity){
            similarity=0;
            if(voice==null||Mean==null||Encounters<3||voice.Frames<80||at<=Last)return 0;
            similarity=FaceModel.Similarity(Mean,voice.Cells);
            double quality=Math.Min(1,voice.Frames/180.0);
            // A highly consistent voice must not accept a much weaker
            // look-alike just because the global cosine floor was passed.
            double gate=Math.Max(.50,.75*Coherence)+.11*(1-quality);
            double reliability=1-ExpectedError;
            double access=Math.Pow(.5,(at-Last)/(86400*14*Math.Max(.1,retention)));
            return Life.Unit((similarity-gate)/(1-gate))*Math.Sqrt(Coherence)*reliability*access*
                (Encounters/(Encounters+1.5));
        }
        double ExpectedError {get{return Error*Checks/(Checks+3.0);}}
        internal double RecallEvidence(SpeechPrint voice,double at,double retention,out VoiceConfidence.Sample prediction){
            prediction=default(VoiceConfidence.Sample);
            double similarity;
            double support=Evidence(voice,at,retention,out similarity);
            if(!(support>=.12))return 0;
            Confidence.Expire(at);
            prediction=Confidence.Predict(voice.Frames,at,similarity,ExpectedError);
            return RecallStrength(prediction,support);
        }
        internal double RecallStrength(VoiceConfidence.Sample prediction,double support){
            // Preserve eligibility, including the later visual check. At .20
            // the decaying signal is still above .10 after eight seconds.
            if(support<=.20)return support;
            double prior=ExpectedError,estimate=Confidence.Estimate(prediction,prior);
            if(estimate==prior)return support;
            // Scale only the evidence above the protected floor when
            // attenuating. Clamping a scaled signal and blending it back
            // can make a weaker observation outrank a stronger one.
            double ratio=(1-estimate)/(1-prior);
            if(ratio<1)return .20+(support-.20)*ratio;
            return support+Life.Unit((support-.20)/.10)*support*(ratio-1);
        }
        // A recalled image is a prediction. Only a separate observation can
        // evaluate it. Similar excerpts may both come from a different source.
        internal VoiceComparison Review(float[] cue,SpeechPrint check,double visualError,TrialError trial=null,
            VoiceConfidence.Sample? prediction=null){
            if(Checks>=Recalls||Mean==null)return VoiceComparison.Unavailable;
            double first=FaceModel.Similarity(Mean,cue),second=FaceModel.Similarity(Mean,check.Cells);
            double pair=FaceModel.Similarity(cue,check.Cells);
            double weaker=Math.Min(first,second),strongest=Math.Max(pair,Math.Max(first,second));
            // Both excerpts must fit the mean. A much closer pairing on
            // just one side is ambiguous. The two raw excerpts may be
            // farther apart than either is from their less noisy mean.
            const double slack=.08;
            bool support=pair>=.65&&weaker>=Math.Max(.68,Coherence-slack)&&strongest-weaker<=slack;
            if(support){
                // Unit vectors: remove the component along the learned mean
                // from each excerpt. Their remaining dot product can reveal
                // a shared change of source or recording conditions. Keep
                // that case unscored if the common shift exceeds both the
                // usual spread plus tolerance and the pair's disagreement.
                double common=pair-first*second;
                double spread=1-Coherence*Coherence;
                if(common>Math.Max(spread+slack,1-pair))return VoiceComparison.Ambiguous;
            }
            bool conflict=pair<.50&&second<.50;
            if(!support&&!conflict)return VoiceComparison.Ambiguous;
            // A clear contradiction contributes the acoustic part of the
            // error. Ambiguity above contributes neither a vote nor a reward.
            double error=(conflict?.8:0)+.2*Life.Unit(visualError);
            if(prediction.HasValue)Confidence.Reserve(trial,prediction.Value);
            TrialError.Observe(trial,error,12,ref Checks,ref Error);
            return conflict?VoiceComparison.Conflicting:VoiceComparison.Compatible;
        }
    }

    // Only two scalar contrasts survive a frame. This is a weak
    // articulation cue, not lip reading, speaker proof or an image history.
    internal sealed class SpeakerBinding
    {
        internal static double Clock {get{return System.Diagnostics.Stopwatch.GetTimestamp()/(double)System.Diagnostics.Stopwatch.Frequency;}}
        const double FrameGap=.65,FinalGap=.55,ReviewSpan=8,Separation=.35;
        struct View {
            internal double At,ContinuousSince,IdentifiedSince;
            internal Person Owner;internal bool Seen;internal double Contrast,Reference;
            internal object DirectRun;
            internal long Segment;
        }
        readonly List<View> views=new List<View>();
        internal readonly SpeakerFlow Flow=new SpeakerFlow();
        bool enabled;
        internal bool Enabled {
            get{return enabled;}
            set{if(enabled&&!value)Clear();enabled=value;}
        }
        double lastClip=-1000,lastPair=-1000;
        int generation,trial;
        long sequence;
        // Track outstanding summaries so timeout or revocation can erase
        // them even when no decoder result arrives.
        readonly List<Window> decoding=new List<Window>();
        sealed class PendingVoice {
            internal Person Person;
            internal double At,End,LastFrame,ConfirmedAt,VisualError;
            internal double ViewTime,ViewGain;
            internal long CueSequence,ViewSequence;
            internal int Session;
            internal VoiceConfidence.Sample Prediction;
            internal bool Confirmed,Contested,Recorded;
            internal CueEvidence Evidence;
            internal float[] Cue;
            internal byte[] ReplayShape;
        }
        PendingVoice pending;
        VoiceConfidence calibration;
        int calibrationSession;
        void ClearCalibration(){
            if(calibration!=null)calibration.Clear();
            calibration=null;
        }
        // The detailed cue is still erased at the end of its short trial.
        // These coarse marks live only in this enabled receiver session.
        struct TransientMark {
            internal double At;
            internal long Sequence;
            internal bool Spacing,ShortCue;
            internal int Rhythm;
            internal VoiceReplay.CueMark Mark;
            internal CueEvidence Evidence;
        }
        readonly List<TransientMark> marks=new List<TransientMark>();
        SpeakerTrace cueOwner;
        int cueSession;
        void ClearCues(){
            marks.Clear();cueOwner=null;
        }
        // Anchor the comparison window at the first scored cue. A replay
        // retains its own exclusion from training but cannot renew that window.
        CueEvidence PreviousEvidence(Window clip,SpeakerTrace owner){
            if(clip.ReplayShape==null||owner!=cueOwner)return null;
            foreach(var cue in marks){
                if(cue.Evidence==null||!cue.Evidence.View.Recorded)continue;
                if(cue.ShortCue&&cue.Rhythm!=clip.ShortRhythm)continue;
                if(cue.Mark.Matches(clip.ReplayShape,cue.ShortCue))return cue.Evidence;
            }
            return null;
        }
        CueEvidence RememberCue(Window clip,SpeakerTrace owner,int session,bool spacing=false){
            if(cueOwner!=owner||cueSession!=session)ClearCues();
            CueEvidence prior=null;
            if(!spacing){
                prior=clip.PriorOwner==owner&&clip.PriorSession==session?
                    clip.PriorEvidence:PreviousEvidence(clip,owner);
            }
            // A short recall is eligible only with exact 24-bin rhythm
            // agreement as well as the stricter, short-lived contrast mark.
            // It cannot exclude a later observation from visible learning.
            bool brief=!spacing&&clip.Duration<2;
            if(brief&&(prior!=null||clip.ShortRhythm==0))return prior;
            var mark=new VoiceReplay.CueMark(clip.ReplayShape,spacing||brief);
            if(!mark.Usable)return prior;
            var fresh=!spacing&&prior==null?new CueEvidence():null;
            cueOwner=owner;cueSession=session;
            marks.Add(new TransientMark{At=clip.At,Sequence=clip.Sequence,Mark=mark,Spacing=spacing,Evidence=fresh,
                ShortCue=brief,Rhythm=spacing?clip.Rhythm:clip.ShortRhythm});
            return prior??fresh;
        }
        bool RepeatedCue(Window clip,bool spacing=false){
            if(clip.Owner.Speaker!=cueOwner)return false;
            foreach(var cue in marks){
                if(cue.ShortCue||cue.Spacing!=spacing)continue;
                // A current trial has a much more selective comparison.
                if(pending!=null&&pending.CueSequence==cue.Sequence)continue;
                if(cue.Mark.Matches(clip.ReplayShape,spacing&&cue.Rhythm!=0&&cue.Rhythm==clip.Rhythm))return true;
            }
            return false;
        }
        // Session-only evidence. Two independent excerpts propose a voice.
        // A third one can verify it without altering either training sample.
        sealed class Candidate {
            internal Person Owner;
            internal float[] First,Second,Original;
            internal double Created,Last,End;
            internal bool Deferred;
        }
        Candidate candidate;
        internal sealed class Recent {
            internal int Rhythm;internal double At;
            internal bool Proposed,Rejected;
            internal int Cadence,CadenceLength,Changes;
            internal byte Variation;
            internal Person Owner;internal byte[] Shape;
            internal void Erase(){VoiceReplay.Erase(ref Shape);Owner=null;}
            internal void Forget(){Erase();Rhythm=Cadence=CadenceLength=Changes=0;Variation=0;}
        }
        readonly List<Recent> used=new List<Recent>();
        SpeakerTrace historyOwner;
        void ClearHistory(){
            if(historyOwner!=null)historyOwner.ClearShift();
            foreach(var item in used)item.Forget();
            used.Clear();historyOwner=null;
        }
        // Proposals, independent checks and learned pairs share one replay
        // history. Record each excerpt once at capture time. Promotion or
        // replacement of a candidate never renews its replay window.
        void Remember(Window clip,bool proposed=false){
            if(clip.Rhythm==0)return;
            if(historyOwner!=null&&historyOwner!=clip.Owner.Speaker)ClearHistory();
            historyOwner=clip.Owner.Speaker;
            var item=new Recent{At=clip.At,Rhythm=clip.Rhythm,Proposed=proposed};
            if(clip.ReplayShape!=null){
                int keep=2;
                for(int i=used.Count-1;i>=0;i--)
                    if(used[i].Shape!=null&&keep--<=0)used[i].Erase();
                item.Owner=clip.Owner;item.Shape=clip.ReplayShape;clip.ReplayShape=null;
                int variation=VoiceReplay.Variation(item.Shape);
                if(variation>=0){
                    item.CadenceLength=item.Shape.Length;item.Variation=(byte)variation;
                    item.Cadence=VoiceReplay.Cadence(item.Shape,0);
                    item.Changes=VoiceReplay.Changes(item.Shape);
                }
            }
            used.Add(item);
        }
        void CompareRecent(Window clip,short[] pcm){
            // A detailed replay has priority. A duration mismatch outside
            // the short-offset comparison can still use the same coarse
            // contradictions both before and after details expire.
            // With a one-bit discrepancy also require a one-bin rhythm match
            // unless the original crude rhythm was retired with a proposal.
            int size=clip.ReplayShape.Length;
            int variation=used.Any(x=>x.CadenceLength>0)?VoiceReplay.Variation(clip.ReplayShape):-1;
            if(variation>=0&&used.Any(x=>x.Shape==null&&x.CadenceLength==size)){
                List<Recent> conflicts=null;
                for(int lag=-12;lag<=12;lag++){
                    int code=VoiceReplay.Cadence(clip.ReplayShape,lag);
                    if(lag==-12){
                        foreach(var old in used){
                            if(old.Shape!=null||old.Rejected||old.CadenceLength!=size||
                                !Repeated(old.Rhythm,clip.Rhythm))continue;
                            if(conflicts==null)conflicts=new List<Recent>();
                            conflicts.Add(old);
                        }
                    }
                    if(conflicts!=null)for(int j=conflicts.Count-1;j>=0;j--)
                        if(!VoiceReplay.ReversedPair(conflicts[j].Cadence,code))conflicts.RemoveAt(j);
                    foreach(var old in used){
                        if(old.Shape!=null||old.CadenceLength!=size||Math.Abs(old.Variation-variation)>8||
                            !VoiceReplay.SameCadence(old.Cadence,code))continue;
                        if(old.Cadence==code||old.Rejected||Repeated(old.Rhythm>>1,clip.Rhythm&0x7fffff)||
                            Repeated(clip.Rhythm>>1,old.Rhythm&0x7fffff)){
                            clip.HistoryReplay=true;return;
                        }
                    }
                }
                if(conflicts!=null)foreach(var old in conflicts){
                    if(!VoiceReplay.DifferentChanges(old.Changes,clip.ReplayShape,Math.Abs(old.Variation-variation)>8))continue;
                    if(clip.Different==null)clip.Different=new List<Recent>();
                    clip.Different.Add(old);
                }
            }
            foreach(var item in used){
                bool comparable=variation>=0&&item.CadenceLength>0&&Math.Abs(item.Variation-variation)<=8;
                bool different=false;
                if(item.Shape!=null){
                    if(item.Owner!=clip.Owner)continue;
                    if(Math.Abs(item.Shape.Length-size)<=24){
                        var comparison=VoiceReplay.Compare(item.Shape,pcm,clip.ReplayShape);
                        if(comparison==VoiceReplay.Comparison.Same){clip.HistoryReplay=true;return;}
                        if(comparison!=VoiceReplay.Comparison.Different)continue;
                        different=true;
                    }else if(VoiceReplay.MatchesTrim(item.Shape,clip.ReplayShape)){
                        clip.HistoryReplay=true;return;
                    }
                }
                if(item.Rejected||!Repeated(item.Rhythm,clip.Rhythm))continue;
                bool conflict=different?VoiceReplay.DifferentEnvelope(item.Shape,clip.ReplayShape):
                    comparable&&item.CadenceLength!=size&&
                    VoiceReplay.DifferentSpan(item.CadenceLength,item.Cadence,item.Changes,clip.ReplayShape);
                if(!conflict)continue;
                if(clip.Different==null)clip.Different=new List<Recent>();
                clip.Different.Add(item);
            }
        }
        void ForgetCandidate(bool established=false){
            if(candidate==null)return;
            // A discarded hypothesis cannot supply a positive vote. Avoid a
            // broad rhythm veto on later speech that happens to sound similar.
            foreach(var item in used)if(item.Proposed){
                item.Proposed=false;item.Rejected=!established;
                if(item.Rejected)item.Rhythm=0;
            }
            Array.Clear(candidate.First,0,candidate.First.Length);
            if(candidate.Second!=null)Array.Clear(candidate.Second,0,candidate.Second.Length);
            candidate=null;
        }
        void CancelProbe(){
            if(pending!=null){
                Array.Clear(pending.Cue,0,pending.Cue.Length);
                VoiceReplay.Erase(ref pending.ReplayShape);
            }
            pending=null;
        }
        bool Follows(Window clip,long cueSequence,double cueEnd){
            return clip.Owner==null&&clip.Generation==generation&&clip.Sequence>cueSequence&&
                clip.SeparatedFrom(cueEnd)&&clip.End<=cueEnd+ReviewSpan;
        }
        bool Intervening(Window clip){
            return pending!=null&&Follows(clip,pending.CueSequence,pending.End);
        }
        bool BeforeView(Window clip){
            return Intervening(clip)&&(!pending.Confirmed||
                (clip.Sequence<=pending.ViewSequence&&clip.End<=pending.ConfirmedAt));
        }
        void FinishDecoding(Window clip,bool failed){
            clip.Release();
            if(!decoding.Remove(clip)||!failed||clip.Owner!=null)return;
            if(Intervening(clip))pending.Contested=true;
            // A queue rejection can precede decoding of the original cue.
            // Attach uncertainty only to older, still possible trials.
            foreach(var earlier in decoding)
                if(Follows(clip,earlier.Sequence,earlier.End))earlier.Interrupted=true;
        }
        void RecordViewWhenReady(Bird b){
            if(pending==null||!pending.Confirmed||pending.Contested||pending.Recorded)return;
            if(decoding.Any(BeforeView))return;
            pending.Recorded=true;
            b.Attention.Recall.RecordError(pending.Person,pending.VisualError,pending.ViewTime,pending.ViewGain,
                pending.Evidence==null?null:pending.Evidence.View);
        }
        internal void Expire(Bird b){
            bool ownHistory=false,ownCues=false,ownCalibration=false;
            foreach(var p in b.People)if(p.Owner){
                p.Speaker.ExpireVerification(b.ObservationTime);
                if(p.Speaker.Confidence==calibration&&p.Vector!=null&&p.Speaker.Mean!=null&&p.Engram.Pattern!=null)
                    ownCalibration=true;
                if(p.Speaker==cueOwner&&p.Vector!=null&&p.Engram.Pattern!=null&&p.Speaker.Mean!=null)
                    ownCues=true;
                if(p.Speaker==historyOwner&&p.Vector!=null&&p.Engram.Pattern!=null&&
                    (p.Speaker.Encounters==0||p.Speaker.Mean!=null))ownHistory=true;
            }
            if(calibration!=null&&(!ownCalibration||!Enabled||!b.Attention.Recall.Enabled||
                calibrationSession!=b.Attention.Recall.Session))ClearCalibration();
            if(historyOwner!=null&&!ownHistory)ClearHistory();
            if(cueOwner!=null){
                if(!ownCues||cueSession!=b.Attention.Recall.Session)ClearCues();
                else{
                    double now=b.ObservationTime;
                    // Rejected fragments only need to cover the spacing
                    // interval. They never evict an independent recall cue.
                    if(marks.Count>0&&now<marks[marks.Count-1].At)ClearCues();
                    for(int i=marks.Count-1;i>=0;i--){
                        var mark=marks[i];
                        if(!CameraTimeline.WithinGap(now,mark.At,mark.Spacing||mark.ShortCue?25:60))marks.RemoveAt(i);
                    }
                    if(marks.Count==0)cueOwner=null;
                }
            }
            if(!Enabled||!b.Attention.Recall.Enabled||b.Paused||b.Action==Act.Uyuyor||!b.Vitals.Alive){
                if(views.Count!=0||Flow.Started!=0||candidate!=null||pending!=null||used.Count!=0||cueOwner!=null)Clear();
                return;
            }
            Flow.Expire(b.ObservationTime);
            for(int i=decoding.Count-1;i>=0;i--){
                var clip=decoding[i];
                if(b.ObservationTime>clip.At+3)FinishDecoding(clip,true);
                else if(clip.PriorEvidence!=null&&(b.ObservationTime<clip.At||
                    clip.PriorSession!=b.Attention.Recall.Session||clip.PriorOwner.Mean==null||
                    !b.People.Any(p=>p.Owner&&p.Speaker==clip.PriorOwner&&p.Vector!=null&&p.Engram.Pattern!=null)))
                    Discard(clip);
                else if(clip.Owner!=null&&(b.ObservationTime<clip.At||!clip.Owner.Owner||
                    clip.Owner.Vector==null||clip.Owner.Engram.Pattern==null||!b.People.Contains(clip.Owner)))
                    Discard(clip);
            }
            foreach(var item in used)if(item.Shape!=null&&(b.ObservationTime-item.At>60||
                b.ObservationTime<item.At||!item.Owner.Owner||item.Owner.Vector==null||
                item.Owner.Engram.Pattern==null||item.Owner.Speaker.Encounters>0&&item.Owner.Speaker.Mean==null||
                !b.People.Contains(item.Owner)))item.Erase();
            used.RemoveAll(item=>item.Rejected&&item.Shape==null&&item.CadenceLength==0);
            while(used.Count>0&&(b.ObservationTime-used[0].At>900||b.ObservationTime<used[used.Count-1].At)){
                used[0].Forget();
                used.RemoveAt(0);
            }
            if(used.Count==0&&historyOwner!=null)ClearHistory();
            if(candidate!=null&&(b.ObservationTime<candidate.Last||b.ObservationTime-candidate.Created>900||
                !b.People.Contains(candidate.Owner)||!candidate.Owner.Owner||candidate.Owner.Vector==null||
                candidate.Owner.Engram.Pattern==null||candidate.Original!=candidate.Owner.Speaker.Mean))
                ForgetCandidate();
            if(pending!=null&&(b.ObservationTime<pending.At||b.ObservationTime-pending.At>ReviewSpan||
                (pending.Confirmed&&b.ObservationTime<pending.ViewTime)||
                pending.Session!=b.Attention.Recall.Session||!b.People.Contains(pending.Person)||!pending.Person.Owner||
                pending.Person.Vector==null||pending.Person.Speaker.Mean==null))CancelProbe();
        }
        internal bool ConfirmView(Bird b,Person person,double residual,double sampledAt,double firstView=double.NaN,
            double? predictionGain=null){
            Expire(b);if(pending==null)return false;
            // The next passerby says nothing about who was speaking earlier.
            if(person!=pending.Person){CancelProbe();return false;}
            if(pending.Confirmed||pending.Contested||views.Count==0||b.ObservationTime<=pending.At)return false;
            // The identity callback precedes ViewAt for this same camera frame.
            // Compare acquisition times, never UI delivery time or bird age.
            var last=views[views.Count-1];
            if(!double.IsNaN(firstView)&&!(firstView>pending.End&&last.Seen&&last.Owner==person&&
                last.IdentifiedSince<=firstView&&last.At>=firstView))return false;
            if(!(sampledAt>pending.End&&sampledAt<=pending.End+ReviewSpan&&
                sampledAt>last.At&&CameraTimeline.WithinGap(sampledAt,last.At,FrameGap)&&
                last.ContinuousSince<=pending.LastFrame))return false;
            pending.Confirmed=true;pending.ConfirmedAt=sampledAt;pending.VisualError=Life.Unit(residual);
            pending.ViewSequence=sequence;pending.ViewTime=b.ObservationTime;
            pending.ViewGain=predictionGain??b.Attention.Recall.Strength(pending.ViewTime);
            RecordViewWhenReady(b);
            return true;
        }
        // A discontinuity invalidates unfinished comparisons. It does not
        // make a previously heard excerpt independent within this session.
        void BreakTrack(){
            if(historyOwner!=null)historyOwner.ClearShift();
            foreach(var clip in decoding)clip.Release();
            Flow.AbandonPending();views.Clear();decoding.Clear();
            generation++;CancelProbe();ForgetCandidate();
        }
        internal void Clear(){
            ClearCalibration();ClearCues();ClearHistory();BreakTrack();Flow.Clear();lastClip=lastPair=-1000;
        }
        internal static double Mouth(SoftwareBitmap gray,BitmapBounds box,out double control){
            control=Double.NaN;
            if((ulong)box.X+box.Width>(ulong)gray.PixelWidth||(ulong)box.Y+box.Height>(ulong)gray.PixelHeight||
                !IndependentSpeechGrid((int)box.Width,(int)box.Height))return Double.NaN;
            using(var buffer=gray.LockBuffer(BitmapBufferAccessMode.Read))
            using(var reference=buffer.CreateReference()){
                IntPtr ptr;uint length;((CameraBufferAccess)(object)reference).GetBuffer(out ptr,out length);
                var plane=buffer.GetPlaneDescription(0);
                // A control inside the same face responds to head movement,
                // camera exposure and tracking jitter without looking outside it.
                control=ContrastAt(ptr,length,plane,box,30);
                return ContrastAt(ptr,length,plane,box,60);
            }
        }
        internal static int ContrastRow(int y,int height,int topPercent,int sample){
            return y+(int)((long)height*(topPercent+3*sample)/100);
        }
        internal static int ContrastColumn(int x,int width,int sample){
            // Reflect the sampled pixel index about the centre of the face.
            int inward=Math.Min(sample,9-sample);
            int offset=(int)((long)width*(73+6*inward)/200);
            return x+(sample<5?offset:width-1-offset);
        }
        internal static bool IndependentSpeechGrid(int width,int height){
            // Pixels are integral. On small crops several nominal probes can
            // collapse onto one pixel, amplifying a single edge or highlight.
            if(width<=0||height<=0||ContrastRow(0,height,30,9)>=ContrastRow(0,height,60,0))return false;
            for(int i=1;i<10;i++){
                if(ContrastColumn(0,width,i)<=ContrastColumn(0,width,i-1)||
                    ContrastRow(0,height,30,i)==ContrastRow(0,height,30,i-1)||
                    ContrastRow(0,height,60,i)==ContrastRow(0,height,60,i-1))return false;
            }
            return true;
        }
        static double ContrastAt(IntPtr ptr,uint length,BitmapPlaneDescription plane,BitmapBounds box,int top){
            double darkest=255,total=0;
            for(int y=0;y<10;y++){
                int row=ContrastRow((int)box.Y,(int)box.Height,top,y);
                int sum=0,low=255,high=0,black=0,white=0;
                for(int x=0;x<10;x++){
                    int col=ContrastColumn((int)box.X,(int)box.Width,x);
                    int k=plane.StartIndex+row*plane.Stride+col;
                    if(k<0||k>=length)return Double.NaN;
                    int sample=Marshal.ReadByte(ptr,k);
                    sum+=sample;low=Math.Min(low,sample);high=Math.Max(high,sample);
                    if(sample==0)black++;
                    if(sample==255)white++;
                }
                // Discard one extreme at each end. Any remaining black or
                // white clipping leaves the exposure-corrected level unknown.
                if(black>1||white>1)return Double.NaN;
                double value=(sum-low-high)/8.0;
                total+=value;darkest=Math.Min(darkest,value);
            }
            double mean=total/10;
            // A common exposure gain changes both quantities in proportion.
            // In dim patches a single grey level can exceed the motion threshold.
            return mean>=25?(mean-darkest)/mean:Double.NaN;
        }
        internal void ViewAt(double at,bool seen,Person single,double contrast,double reference=0,object directRun=null,long segment=0){
            if(!Enabled)return;
            if(double.IsNaN(at)||double.IsInfinity(at)){BreakTrack();return;}
            if(views.Count>0&&at<=views[views.Count-1].At){
                // An identical callback neither adds a frame nor erases the
                // preceding track. Conflicting observations remain ambiguous.
                var prior=views[views.Count-1];
                if(at==prior.At&&seen==prior.Seen&&single==prior.Owner&&segment==prior.Segment&&
                    contrast.Equals(prior.Contrast)&&reference.Equals(prior.Reference))return;
                BreakTrack();return;
            }
            while(views.Count>0&&at-views[0].At>ReviewSpan)views.RemoveAt(0);
            var current=new View{At=at,Seen=seen,Owner=single,Contrast=contrast,Reference=reference,DirectRun=directRun,
                ContinuousSince=at,IdentifiedSince=at,Segment=segment};
            if(views.Count>0){
                var last=views[views.Count-1];
                if(CameraTimeline.WithinGap(at,last.At,FrameGap)&&!(seen&&last.Seen&&last.Segment!=segment)){
                    // A real frame of an empty room is evidence of camera coverage.
                    // Only uninterrupted identity also connects two visible moments.
                    current.ContinuousSince=last.ContinuousSince;
                    if(seen&&single!=null&&last.Seen&&single==last.Owner)current.IdentifiedSince=last.IdentifiedSince;
                }
            }
            views.Add(current);
        }
        internal sealed class Window
        {
            internal SpeakerFlow.Ticket Ticket;
            internal long Sequence;
            internal bool Finished,Interrupted;
            internal byte[] ReplayShape;
            internal bool CueReplay,HistoryReplay,SpacingReplay;
            internal CueEvidence PriorEvidence;
            internal SpeakerTrace PriorOwner;
            internal int PriorSession,ShortRhythm;
            internal void Release(){
                PriorOwner=null;PriorEvidence=null;PriorSession=ShortRhythm=0;
                VoiceReplay.Erase(ref ReplayShape);
            }
            internal List<Recent> Different;
            internal int Generation,Trial;
            internal Person Owner;
            internal double At;
            internal bool PeerVisible;
            internal int Rhythm;
            internal double Synchrony,VerifiedFloor;
            internal bool Distinct,Measured,Reviewable,TimingConflict;
            internal double Duration,End,LastFrame;
            internal double? CapturedStart;
            internal double Start {get{return CapturedStart??End-Duration;}}
            internal bool SeparatedFrom(double cueEnd){
                // Subtract the two acquisition stamps first. Reconstructing an
                // absolute start before comparing it rounds the interval twice.
                double gap=(End-cueEnd)-Duration;
                return gap>=Separation-VisualClock.RoundingAllowance(End);
            }
        }
        // Every PCM phase contributes. Subtracting a local reference before
        // accumulating keeps a fixed microphone offset out of the variance.
        static double LogEnergy(short[] pcm,int from,int to,double left=0,double right=0){
            int reference=pcm[from];
            long total=0,squares=0;
            for(int i=from;i<to;i++){
                int value=pcm[i]-reference;
                total+=value;squares+=(long)value*value;
            }
            // The first complete sample is the reference. Accumulate the
            // two fractional cells in the same moments before taking the log.
            double mass=to-from+left+right,sum=total,power=squares;
            if(left>0){
                double d=pcm[from-1]-reference;
                sum+=left*d;power+=left*d*d;
            }
            if(right>0){
                double d=pcm[to]-reference;
                sum+=right*d;power+=right*d*d;
            }
            double mean=sum/mass;
            return Math.Log(1+Math.Max(0,power/mass-mean*mean));
        }
        // A gain-insensitive 24-bit summary of loud and quiet intervals.
        // Repetition is grounds to withhold a vote, never evidence of identity.
        internal static int RhythmOf(short[] pcm){
            const int bins=24;
            if(pcm==null||pcm.Length<bins)return 0;
            double meanChange=0;var energy=new double[bins];
            for(int k=0;k<bins;k++){
                int from=k*pcm.Length/bins,to=(k+1)*pcm.Length/bins;
                energy[k]=LogEnergy(pcm,from,to);meanChange+=(energy[k]-energy[0])/bins;
            }
            int bits=0;
            for(int k=0;k<bins;k++)if(energy[k]-energy[0]>meanChange)bits|=1<<k;
            return bits;
        }
        static bool Repeated(int a,int b){
            int count=0;
            for(int d=a^b;d!=0;d&=d-1)count++;
            return count<4;
        }
        VoiceResult Consider(Person p,Window clip,SpeechPrint voice){
            if(p.Speaker.Encounters>=3)return VoiceResult.Mismatch;
            if(p.Speaker.Encounters>0&&p.Speaker.Mean==null)return VoiceResult.MissingProfile;
            if(clip.At-p.Speaker.Last<25)return VoiceResult.Spacing;
            if(voice.Frames<120)return VoiceResult.ShortVector;
            if(clip.Rhythm==0||!clip.Distinct)return VoiceResult.WeakTiming;
            bool restarted=false;
            if(candidate!=null){
                if(candidate.Owner!=p)return VoiceResult.UncertainFace;
                if(clip.At-candidate.Last<25||clip.Start<=candidate.End)return VoiceResult.Spacing;
                // Replay was checked before routing this excerpt here. It
                // cannot dislodge a pending pair or endorse another one.
                if(FaceModel.Similarity(candidate.First,voice.Cells)<.68||
                    candidate.Second!=null&&FaceModel.Similarity(candidate.Second,voice.Cells)<.68){
                    // A failed independent check invalidates the provisional
                    // hypothesis. Its replacement still needs two fresh events.
                    ForgetCandidate();restarted=true;
                }
            }
            Remember(clip,true);
            if(candidate==null){
                candidate=new Candidate{Owner=p,Original=p.Speaker.Mean,First=(float[])voice.Cells.Clone(),
                    Created=clip.At,Last=clip.At,End=clip.End};
                return restarted?VoiceResult.Restarted:VoiceResult.Provisional;
            }
            if(candidate.Second==null){
                candidate.Second=(float[])voice.Cells.Clone();
                candidate.Last=clip.At;candidate.End=clip.End;return VoiceResult.Provisional;
            }
            // Alternating similar speakers can each pass a global threshold.
            // An exceptionally close pair and a distant third do not form
            // one coherent cluster, regardless of their arrival order.
            double ab=FaceModel.Similarity(candidate.First,candidate.Second);
            double ac=FaceModel.Similarity(candidate.First,voice.Cells);
            double bc=FaceModel.Similarity(candidate.Second,voice.Cells);
            double nearest=Math.Max(ab,Math.Max(ac,bc)),farthest=Math.Min(ab,Math.Min(ac,bc));
            // Use relative spread for a nearly duplicated pair. Do not turn
            // small differences inside an already tight cluster into a veto.
            if(nearest-farthest>.18||(nearest>.97&&nearest-farthest>.08)){
                ForgetCandidate();return VoiceResult.Mismatch;
            }
            // One unusually close pair may be the same speaker twice with
            // a second voice in between. Require a new independent check
            // when the spread is large relative to the overall separation.
            // Scaling by the closest pair exaggerates small accidental
            // agreements when noise is concentrated on a few dimensions.
            // Never add a third speech vector to the candidate.
            bool balancedCheck=candidate.Deferred&&Math.Abs(ac-bc)<=.05&&Math.Min(ac,bc)>=ab-.09;
            if(!balancedCheck&&nearest-farthest>Math.Max(.045,.40*(1-farthest))){
                if(candidate.Deferred){ForgetCandidate();return VoiceResult.Inconclusive;}
                candidate.Deferred=true;candidate.Last=clip.At;candidate.End=clip.End;
                return VoiceResult.Deferred;
            }
            // Estimate similarity to a normalized two-sample mean. The
            // held-out sample affects confidence only, never the weights.
            double scale=Math.Sqrt((1+ab)/2);
            double floor=Math.Max(.68,Math.Min(ab,(ac+bc)/2)/scale-Math.Max(.045,nearest-farthest));
            p.Speaker.Establish(candidate.First,candidate.Second,clip.At,floor);
            if(p.Speaker.Last==clip.At)lastPair=clip.At;
            ForgetCandidate(p.Speaker.Last==clip.At);
            return p.Speaker.Last==clip.At?VoiceResult.Learned:VoiceResult.Unchanged;
        }
        static bool ReferenceShift(double rise,double fall){
            double smaller=Math.Min(Math.Abs(rise),Math.Abs(fall));
            return smaller>=.055&&Math.Abs(rise+fall)<=.25*smaller;
        }
        // Identify abrupt changes in the reference alone, before testing
        // audio or fitting a common scale. Only one dominant flash shared
        // by both regions can be masked in the acoustic comparison.
        double SharedFlash(double start,double end,out FaceContrast.Transients reference){
            reference=new FaceContrast.Transients();
            double total=0,peak=0,when=double.NaN,middle=start+.5*(end-start);
            for(int i=1;i<views.Count;i++){
                var a=views[i-1];var b=views[i];
                if(a.At<start||b.At>end)continue;
                double rise=b.Reference-a.Reference;
                total+=rise*rise;
                if(i+1==views.Count||views[i+1].At>end)continue;
                var c=views[i+1];double fall=c.Reference-b.Reference;
                if(!ReferenceShift(rise,fall))continue;
                double power=rise*rise+fall*fall;
                if(CameraTimeline.WithinGap(c.At,a.At,FrameGap))reference.Add(i,b.At,middle,power);
                double x=b.Contrast-a.Contrast,y=c.Contrast-b.Contrast;
                if(x*y>=0||Math.Min(Math.Abs(x),Math.Abs(y))<.045)continue;
                if(power>peak){peak=power;when=b.At;}
            }
            reference.Select(total);
            return peak>.8*total?when:double.NaN;
        }
        // A shift can span several camera exposures.
        // Choose its edges from the two strongest opposite changes in
        // the reference alone. Do not search for a cut that improves fit.
        bool SharedStep(double start,double end){
            double rise=0,fall=0,total=0;
            int up=-1,down=-1;
            for(int i=1;i<views.Count;i++){
                var a=views[i-1];var b=views[i];
                if(a.At<start||b.At>end)continue;
                double change=b.Reference-a.Reference;
                total+=change*change;
                if(change>rise){rise=change;up=i;}
                if(change<fall){fall=change;down=i;}
            }
            int first=Math.Min(up,down),last=Math.Max(up,down);
            if(first<0||last-first<2||!ReferenceShift(rise,fall)||rise*rise+fall*fall<=.8*total)return false;
            bool brief=CameraTimeline.WithinGap(views[last].At,views[first].At,FrameGap);
            if(!brief&&last-first<3)return false;
            var before=new FaceContrast();var during=new FaceContrast.ShiftInterval();var after=new FaceContrast();
            double middle=start+.5*(end-start);
            for(int i=0;i<views.Count;i++){
                var frame=views[i];
                if(frame.At<start||frame.At>end)continue;
                if(i<first)before.Add(frame.At,middle,frame.Contrast,frame.Reference);
                else if(i<last)during.Add(frame.At,middle,frame.Contrast,frame.Reference);
                else after.Add(frame.At,middle,frame.Contrast,frame.Reference);
            }
            return during.Shared(before,after,brief);
        }
        bool SharedContrast(double start,double end,double flash,bool withheldReference=false,double other=double.NaN){
            var motion=new FaceContrast();
            double middle=start+.5*(end-start);
            foreach(var frame in views){
                if(frame.At<start||frame.At>end||frame.At==flash||frame.At==other)continue;
                motion.Add(frame.At,middle,frame.Contrast,frame.Reference);
            }
            return withheldReference?motion.SharedAfterTransient:motion.Shared;
        }
        // The two changes touching one exposure are not two independent
        // observations. A single impulse or step can give perfect correlation.
        static bool Distributed(double[] mouth,double[] envelope,int n,int used){
            double total=0,most=0,prior=0;
            int peak=0;
            for(int i=0;i<n;i++){
                double power=double.IsNaN(mouth[i])?0:mouth[i]*mouth[i];
                total+=power;
                if(power+prior>most){most=power+prior;peak=i;}
                prior=power;
            }
            // Select solely by visual energy. Compare mean square per
            // edge, so longer clips do not dilute an isolated excursion.
            // Four times the RMS of the rest means 16 times its power.
            if(most*(used-2)<2*16*(total-most))return true;
            // When one exposure dominates the visible change, test the
            // remainder without both its edges. This can only veto a match.
            return SupportedOutside(mouth,envelope,n,used,peak);
        }
        static bool SupportedOutside(double[] mouth,double[] envelope,int n,int used,int peak){
            // Tiny fluctuations outside a dominant event carry no support.
            double x=0,y=0;int left=used;
            for(int i=0;i<n;i++){
                if(double.IsNaN(mouth[i]))continue;
                if(i==peak||i==peak-1){left--;continue;}
                x+=mouth[i];y+=envelope[i];
            }
            // Use the minimum visible excursion from Capture, keeping the
            // same ratio of visual variation to log energy as the full clip.
            return left>=4&&x>=.045&&y>=.45&&
                Correlation(mouth,envelope,n,0,peak)>=.60+1.4/Math.Max(6,left);
        }
        // A steady background of motion can hide a single unusual frame
        // from the raw power test. Correlation sees departures from that
        // background. Compare each pair with the other visual edges only.
        static double Excursion(double a,double b,double sum,double squares,int rest,out bool dominant){
            double mean=(sum-a-b)/rest;
            double spread=Math.Max(0,(squares-a*a-b*b)/rest-mean*mean);
            a-=mean;b-=mean;
            double power=a*a+b*b;
            // Keep the fourfold RMS test. With a twofold departure,
            // require both changes to stand out above the background.
            // One large change beside a typical one can be a gain shift.
            dominant=power>=2*16*spread;
            if(dominant)return power;
            return power>=2*4*spread&&a>0&&b>0&&a*a>=spread&&b*b>=spread?power:0;
        }
        static bool ContrastSupport(double[] mouth,double[] envelope,int n,int used){
            // Leave six observed changes for a separate correlation.
            if(used<8)return true;
            double sum=0,squares=0;
            for(int i=0;i<n;i++){
                if(double.IsNaN(mouth[i]))continue;
                sum+=mouth[i];squares+=mouth[i]*mouth[i];
            }
            int rest=used-2,peak=-1;
            bool dominant=false;
            double strongest=0;
            for(int i=1;i<n;i++){
                double a=mouth[i-1],b=mouth[i];
                if(double.IsNaN(a)||double.IsNaN(b))continue;
                bool strong;
                double power=Excursion(a,b,sum,squares,rest,out strong);
                // Give the original dominant event priority. A weaker pair
                // cannot displace it, even if it matches the sound better.
                if(power>0&&((strong&&!dominant)||(strong==dominant&&power>strongest))){
                    strongest=power;peak=i;dominant=strong;
                }
            }
            if(peak<0)return true;
            // A visual peak alone cannot explain a modulated sound. Check
            // the same pair in the audio, without searching for another.
            sum=squares=0;
            for(int i=0;i<n;i++){
                if(double.IsNaN(mouth[i]))continue;
                sum+=envelope[i];squares+=envelope[i]*envelope[i];
            }
            bool loud;
            if(Excursion(envelope[peak-1],envelope[peak],sum,squares,rest,out loud)==0)return true;
            if(dominant&&loud)return SupportedOutside(mouth,envelope,n,used,peak);
            // For a less extreme coincidence, withhold only if the other
            // changes fail the basic alignment test at this very same lag.
            return Correlation(mouth,envelope,n,0,peak)>=.60;
        }
        static double Correlation(double[] a,double[] b,int n,int shift,int peak=-1){
            double x=0,y=0,xx=0,yy=0,xy=0;
            int used=0;
            for(int i=0;i<n;i++){
                // Keep the original time axis under every shifted control.
                if(double.IsNaN(a[i])||i==peak||i==peak-1)continue;
                used++;
                double u=a[i],v=b[(i+shift)%n];
                x+=u;y+=v;xx+=u*u;yy+=v*v;xy+=u*v;
            }
            double variance=(used*xx-x*x)*(used*yy-y*y);
            return variance>1e-8?Math.Max(-1,Math.Min(1,(used*xy-x*y)/Math.Sqrt(variance))):0;
        }
        static bool RepeatingMotion(double[] changes,int n){
            for(int lag=2;lag<=(n+1)/2;lag++){
                double difference=0,scale=0;
                for(int k=lag;k<n;k++){
                    if(double.IsNaN(changes[k])||double.IsNaN(changes[k-lag]))continue;
                    difference+=Math.Abs(changes[k]-changes[k-lag]);
                    scale+=changes[k]+changes[k-lag];
                }
                if(scale>.06&&difference<.045*scale)return true;
            }
            return false;
        }
        const int EnergyRadius=1280,MinimumCoverage=640; // 80 ms radius, 40 ms required at 16 kHz
        internal static bool EnergyAt(short[] audio,double at,double start,double lag,out double level){
            // A capture between samples covers part of each boundary cell.
            // Recover an integer edge only within clock subtraction error.
            // Frame inclusion in the clip is still tested on the raw stamps.
            double centre=(at-start+lag)*Acoustics.Rate;
            double nearest=Math.Round(centre);
            if(Math.Abs(centre-nearest)<=VisualClock.RoundingAllowance(at)*Acoustics.Rate)centre=nearest;
            double a=Math.Max(0,centre-EnergyRadius),b=Math.Min(audio.Length,centre+EnergyRadius);
            if(!(b-a>=MinimumCoverage)){level=0;return false;}
            int from=(int)Math.Ceiling(a),to=(int)Math.Floor(b);
            level=LogEnergy(audio,from,to,from-a,b-to);
            return true;
        }

        // Compare changes at actual exposure times. The log energy envelope
        // and temporal differences never leave this call or enter the save.
        double SynchronyAt(short[] audio,double start,double end,double flash,double lagSeconds,bool exploratory,
            out bool distinct,out bool global,out bool measured,out bool consistent){
            distinct=false;global=false;measured=false;consistent=true;
            if(audio==null)return 0;
            var support=new SpeechSupport();
            var intervals=new ExposureIntervals();
            double middle=.5*(end-start),guard=(EnergyRadius+1.0)/Acoustics.Rate,priorTime=0;
            var mouth=new double[views.Count];var envelope=new double[views.Count];var reference=new double[views.Count];
            var spacing=new double[views.Count];
            double sumX=0,sumY=0,sumR=0,previousX=0,previousY=0,previousR=0;
            int n=0,observed=0,used=0;bool first=true,previousMasked=false;
            int firstComplete=views.Count,afterComplete=0;
            foreach(var frame in views){
                if(frame.At<start||frame.At>end)continue;
                observed++;
                double level;
                if(!EnergyAt(audio,frame.At,start,lagSeconds,out level))continue;
                if(!first){
                    double x=Math.Abs(frame.Contrast-previousX),y=Math.Abs(level-previousY);
                    double r=Math.Abs(frame.Reference-previousR);
                    // No interpolation and no difference across the gap.
                    if(previousMasked||frame.At==flash)x=double.NaN;
                    else{
                        sumX+=x;sumY+=y;sumR+=r;used++;
                        spacing[n]=frame.At-start-priorTime;
                        intervals.Add(spacing[n],x,y);
                        // Edge frames may belong to a neighbouring clip.
                        // Use only pairs strictly inside this one, with a
                        // complete audio window around each exposure.
                        if(priorTime>0&&frame.At<end&&priorTime+lagSeconds>=guard&&end-frame.At-lagSeconds>=guard){
                            firstComplete=Math.Min(firstComplete,n);afterComplete=n+1;
                            support.Add(priorTime,frame.At-start,middle,guard,x,y);
                        }
                    }
                    mouth[n]=x;envelope[n]=y;reference[n]=r;n++;
                }
                priorTime=frame.At-start;previousMasked=frame.At==flash;
                previousX=frame.Contrast;previousY=level;previousR=frame.Reference;first=false;
            }
            if(used<6||used<n&&used<8||sumX<.10||sumY<1)return 0;
            measured=true;
            double aligned=Correlation(mouth,envelope,n,0);
            global=sumR>.55*sumX&&Correlation(mouth,reference,n,0)>.82;
            double control=global||RepeatingMotion(mouth,n)?1:0;
            // Compare with counterfactual alignments from this same event.
            // A repeating rhythm can have several equally good alignments.
            for(int lag=2;lag<=n-2;lag++)
                control=Math.Max(control,Correlation(mouth,envelope,n,lag));
            // Short sequences have fewer independent changes and much
            // noisier peaks. Require extra separation for those cases.
            distinct=aligned>=.60+1.4/used&&aligned-control>=.16&&Distributed(mouth,envelope,n,used);
            if(exploratory||used<n)distinct=distinct&&used>=8&&aligned>=.89&&aligned-control>=.24;
            // A failed check rules out this clip, not just this lag. Do it
            // before the edge check reuses the array of aligned changes.
            bool supported=distinct&&support.Consistent&&intervals.Consistent(exploratory||used<n)&&
                ContrastSupport(mouth,envelope,n,used)&&intervals.WithinLevels(mouth,envelope,spacing,n,
                    exploratory||used<n,firstComplete,afterComplete);
            // A real edge frame may lack enough adjacent audio for scoring.
            // It can expose a second cycle, but can never improve the score.
            // Reuse the scratch array only after all correlations are done.
            if(distinct&&observed>n+1){
                int count=0;
                foreach(var frame in views){
                    if(frame.At<start||frame.At>end)continue;
                    if(count>0)mouth[count-1]=previousMasked||frame.At==flash?double.NaN:Math.Abs(frame.Contrast-previousX);
                    previousMasked=frame.At==flash;
                    previousX=frame.Contrast;count++;
                }
                if(RepeatingMotion(mouth,count-1))distinct=false;
            }
            consistent=!distinct||supported;
            return aligned;
        }
        const double NominalDelay=.055,DelayRange=.095;

        // Use the early part to propose just one offset inside the existing
        // device range. The late part can reject it, never nominate another.
        // Separate the two sets of camera frames far enough that even the
        // most widely separated candidate windows share no audio samples.
        double EstimateDelay(short[] audio,double start,double end){
            double middle=.5*(end-start);
            double guard=DelayRange+(EnergyRadius+1.0)/Acoustics.Rate;
            if(middle<guard+.4)return double.NaN;
            int early=0,late=0;
            foreach(var frame in views){
                if(frame.At<start||frame.At>end)continue;
                double t=frame.At-start;
                if(t<=middle-guard)early++;
                if(t>=middle+guard)late++;
            }
            if(early<6||late<6)return double.NaN;
            int capacity=Math.Max(early,late);
            var x=new double[capacity];var y=new double[capacity];
            double best=.90,delay=double.NaN;
            for(int i=-8;i<=8;i++){
                double lag=NominalDelay+DelayRange*i/8;
                double score=PartScore(audio,start,end,middle-guard,true,lag,x,y);
                if(score>best){best=score;delay=lag;}
            }
            if(double.IsNaN(delay)||PartScore(audio,start,end,middle+guard,false,delay,x,y)<.85)
                return double.NaN;
            return delay;
        }

        double PartScore(short[] audio,double start,double end,double split,bool early,double lag,double[] x,double[] y){
            double prior=0,previousLevel=0,sumX=0,sumY=0,firstAt=0,lastAt=0;
            int n=0;bool first=true;
            foreach(var frame in views){
                if(frame.At<start||frame.At>end)continue;
                double t=frame.At-start,level;
                if(early?t>split:t<split)continue;
                if(!EnergyAt(audio,frame.At,start,lag,out level))continue;
                if(first)firstAt=t;
                else{
                    x[n]=Math.Abs(frame.Contrast-prior);
                    y[n]=Math.Abs(level-previousLevel);
                    sumX+=x[n];sumY+=y[n];n++;
                }
                first=false;lastAt=t;prior=frame.Contrast;previousLevel=level;
            }
            // A burst of redraws or one strong movement is insufficient.
            if(n<5||lastAt-firstAt<.4||sumX<.05||sumY<.5||!Distributed(x,y,n,n))return 0;
            return Correlation(x,y,n,0);
        }

        double Synchrony(short[] audio,double start,double end,out bool distinct,out bool global,out bool measured,out bool consistent){
            FaceContrast.Transients reference;
            double flash=SharedFlash(start,end,out reference);
            // A disturbance confined to the reference can hide a common
            // movement. The independent visual check can only veto a match.
            if(audio!=null&&(SharedContrast(start,end,flash)||double.IsNaN(flash)&&(
               reference.Count>0&&SharedContrast(start,end,reference.First,true,reference.Second)||
               reference.Count!=1&&SharedStep(start,end)))){
                global=true;distinct=measured=false;consistent=true;return 0;
            }
            double nominal=SynchronyAt(audio,start,end,flash,NominalDelay,false,out distinct,out global,out measured,out consistent);
            // A conflict vetoes the chosen timing. It must not cause another
            // lag to be sought on the same piece of evidence.
            if(distinct||global||audio==null)return nominal;
            // These nearby hardware offsets are alternative explanations
            // of the same observation. They never earn separate votes.
            for(int i=-1;i<=1;i+=2){
                bool fit,common,available,supported;
                double score=SynchronyAt(audio,start,end,flash,NominalDelay+DelayRange*i,true,out fit,out common,out available,out supported);
                if(fit&&!common&&score>=nominal+.08){distinct=true;consistent=supported;measured=available;return score;}
            }
            // Do not fill missing timing, discard a suspect exposure or
            // override a strong contradiction with a fine alignment.
            if(measured&&nominal>=-.60&&double.IsNaN(flash)){
                double delay=EstimateDelay(audio,start,end);
                if(!double.IsNaN(delay)){
                    bool fit,common,available,supported;
                    double score=SynchronyAt(audio,start,end,flash,delay,true,out fit,out common,out available,out supported);
                    if(available&&fit&&!common&&score>=.92&&score>=nominal+.08){
                        distinct=true;consistent=supported;return score;
                    }
                }
            }
            return nominal;
        }
        Window Reject(VoiceResult result){Flow.Skip(result);return null;}
        // The first two direct matches of a new track have no public
        // identity yet. They count for this clip only if the third direct
        // match actually arrived by its end. Never rewrite a view, a
        // previous ticket or the identity interval used to review a cue.
        bool IdentifiedInClip(int index,Person owner,double end){
            var view=views[index];
            if(view.Owner!=null)return view.Owner==owner;
            if(view.DirectRun==null)return false;
            for(int i=Math.Max(0,index-1);i<=index&&i+2<views.Count;i++){
                var a=views[i];var b=views[i+1];var c=views[i+2];
                if(c.At>end||!a.Seen||!b.Seen||!c.Seen||a.Owner!=null||b.Owner!=null||c.Owner!=owner)continue;
                if(a.Segment!=b.Segment||b.Segment!=c.Segment)continue;
                if(a.DirectRun!=view.DirectRun||b.DirectRun!=view.DirectRun||c.DirectRun!=view.DirectRun)continue;
                if(CameraTimeline.WithinGap(b.At,a.At,FrameGap)&&CameraTimeline.WithinGap(c.At,b.At,FrameGap))return true;
            }
            return false;
        }
        internal Window Capture(Bird b,double end,double duration,bool shared,short[] audio=null){
            return Capture(b,new DeviceClip(end,duration),shared,audio);
        }
        internal Window Capture(Bird b,DeviceClip clip,bool shared,short[] audio=null){
            double start=clip.Start,end=clip.End,duration=clip.Duration;
            Expire(b);
            if(!Enabled||!b.Attention.Recall.Enabled||b.Paused||b.Action==Act.Uyuyor||!b.Vitals.Alive)return null;
            if(!(duration>=.82&&duration<=6.1))return Reject(VoiceResult.Duration);
            var owner=b.People.FirstOrDefault(p=>p.Owner&&p.Vector!=null&&p.Engram.Pattern!=null);
            if(owner==null)return Reject(VoiceResult.MissingProfile);
            double previous=start,identifiedSince=0;
            bool visible=false,absent=false;int count=0;long segment=0;
            double lo=1,hi=0;
            for(int index=0;index<views.Count;index++){
                var v=views[index];
                if(v.At<start||v.At>end)continue;
                if(!CameraTimeline.WithinGap(v.At,previous,FrameGap))return Reject(VoiceResult.MissingFrames);
                previous=v.At;identifiedSince=v.IdentifiedSince;count++;
                if(!v.Seen){absent=true;continue;}
                // A mouth contrast jump between disjoint faces is not
                // articulation, even if both later match the same template.
                if(visible&&v.Segment!=segment)return Reject(VoiceResult.UncertainFace);
                segment=v.Segment;
                if(!IdentifiedInClip(index,owner,end)||!(v.Contrast>=0&&v.Contrast<=1)||!(v.Reference>=0&&v.Reference<=1))
                    return Reject(VoiceResult.UncertainFace);
                visible=true;lo=Math.Min(lo,v.Contrast);hi=Math.Max(hi,v.Contrast);
            }
            if(count<3||!CameraTimeline.WithinGap(end,previous,FinalGap))return Reject(VoiceResult.MissingFrames);
            if(visible==absent)return Reject(VoiceResult.UncertainFace);
            // Neither an off-camera talker next to a still face, nor a face
            // that appeared after the sound, provides positive training.
            if(visible&&(b.VisiblePerson!=owner||!b.PersonSeen)||absent&&(b.PersonSeen||b.VisiblePerson!=null))
                return Reject(VoiceResult.UncertainFace);
            if(visible&&hi-lo<.045)return Reject(VoiceResult.StillFace);
            if(absent&&owner.Speaker.Encounters<3)return Reject(VoiceResult.NoHistory);
            bool distinct=false,global=false,measured=false,consistent=true;
            double synchrony=visible?Synchrony(audio,start,end,out distinct,out global,out measured,out consistent):0;
            // A visible bird is a possible source, not evidence of a call.
            if(global)return Reject(VoiceResult.CommonMotion);
            if(visible&&(synchrony<-.60||(shared||synchrony>=.60)&&!distinct))
                return Reject(measured?VoiceResult.WeakTiming:VoiceResult.InsufficientTiming);
            // Freeze eligibility at capture. A later frame cannot retroactively
            // make an already queued observation an independent confirmation.
            bool reviewable=visible&&pending!=null&&pending.Confirmed&&end<=pending.End+ReviewSpan&&
                identifiedSince<=pending.ConfirmedAt&&pending.ConfirmedAt<=previous;
            var window=new Window{At=b.ObservationTime,Owner=visible?owner:null,Generation=generation,Ticket=Flow.Open(b.ObservationTime),
                Sequence=++sequence,
                LastFrame=previous,Reviewable=reviewable,VerifiedFloor=visible?owner.Speaker.VerifiedFloor:0,
                Trial=visible&&pending!=null?trial:0,
                Duration=duration,End=end,CapturedStart=start,PeerVisible=shared,Synchrony=synchrony,Distinct=distinct,Measured=measured,
                TimingConflict=!consistent,Rhythm=visible?RhythmOf(audio):0};
            if(absent){
                window.ReplayShape=VoiceReplay.Describe(audio);
                if(duration<2&&window.ReplayShape!=null)window.ShortRhythm=RhythmOf(audio);
                // Decoding may straddle expiry. Only the scalar scores, not
                // the old sound, can follow this ticket across that boundary.
                window.PriorEvidence=PreviousEvidence(window,owner.Speaker);
                if(window.PriorEvidence!=null){
                    window.PriorOwner=owner.Speaker;window.PriorSession=b.Attention.Recall.Session;
                }
                decoding.Add(window);
            }else if(distinct){
                window.ReplayShape=VoiceReplay.Describe(audio);
                if(window.ReplayShape!=null){
                    if(reviewable)window.CueReplay=VoiceReplay.Matches(pending.ReplayShape,audio,window.ReplayShape);
                    if(!window.CueReplay){
                        window.HistoryReplay=RepeatedCue(window);
                        if(!window.HistoryReplay)CompareRecent(window,audio);
                        if(!window.HistoryReplay)window.SpacingReplay=RepeatedCue(window,true);
                    }
                    if(window.CueReplay||window.HistoryReplay)VoiceReplay.Erase(ref window.ReplayShape);
                    else decoding.Add(window);
                }
            }
            return window;
        }
        bool Claim(Window clip){
            if(clip==null||clip.Finished||generation!=clip.Generation||!Flow.Pending(clip.Ticket))return false;
            clip.Finished=true;return true;
        }
        internal void Discard(Window clip,bool queueFull=false){
            if(!Claim(clip))return;
            FinishDecoding(clip,true);Flow.End(clip.Ticket,queueFull?VoiceResult.QueueFull:VoiceResult.Abandoned);
        }
        internal void Receive(Bird b,Window clip,SpeechPrint voice,bool speech=false,byte[] call=null){
            Expire(b);
            if(!Claim(clip))return;
            var result=VoiceResult.Failed;
            try{result=Evaluate(b,clip,voice,speech,call);}
            finally{
                Flow.End(clip.Ticket,result);
                FinishDecoding(clip,result==VoiceResult.Failed||result==VoiceResult.Expired||
                    result==VoiceResult.NoVector||result==VoiceResult.ShortVector||result==VoiceResult.Abandoned);
                RecordViewWhenReady(b);
            }
        }
        VoiceResult Evaluate(Bird b,Window clip,SpeechPrint voice,bool speech,byte[] call){
            if(!Enabled||!b.Attention.Recall.Enabled||b.Action==Act.Uyuyor||b.Paused||!b.Vitals.Alive)
                return VoiceResult.Abandoned;
            if(b.ObservationTime<clip.At||b.ObservationTime-clip.At>3)return VoiceResult.Expired;
            // Reordered intermediate windows may still contradict this cue.
            // Never let an older result start a recall or roll back lastClip.
            bool late=clip.At<=lastClip;
            if(late&&(!BeforeView(clip)||pending.Contested||pending.Recorded))return VoiceResult.Expired;
            if(voice==null)return VoiceResult.NoVector;
            if(voice.Frames<80)return VoiceResult.ShortVector;
            lastClip=Math.Max(lastClip,clip.At);
            if(clip.PeerVisible&&!speech)return VoiceResult.NoSpeech;
            if(clip.PeerVisible&&b.Mind.Peers.CallOverlap(call))return VoiceResult.OtherCall;
            var p=clip.Owner;
            if(p==null){
                // Intervening speech unlike both the cue and the established
                // voice breaks attribution. It does not identify a new speaker,
                // penalize the old one or release the held-out example for training.
                if(Intervening(clip)&&speech&&voice.Frames>=120&&
                    FaceModel.Similarity(pending.Cue,voice.Cells)<.65&&
                    FaceModel.Similarity(pending.Person.Speaker.Mean,voice.Cells)<.50)
                    pending.Contested=true;
                if(!late&&!b.PersonSeen&&b.VisiblePerson==null){
                    VoiceConfidence.Sample prediction;
                    var recalled=b.Attention.Recall.VoiceCue(b,clip.At,voice,out prediction);
                    if(recalled!=null){
                        CancelProbe();
                        if(calibration!=recalled.Speaker.Confidence)ClearCalibration();
                        calibration=recalled.Speaker.Confidence;calibrationSession=b.Attention.Recall.Session;
                        var evidence=RememberCue(clip,recalled.Speaker,b.Attention.Recall.Session);
                        trial=trial==Int32.MaxValue?1:trial+1;
                        pending=new PendingVoice{Person=recalled,Evidence=evidence,At=clip.At,End=clip.End,LastFrame=clip.LastFrame,
                            CueSequence=clip.Sequence,Session=b.Attention.Recall.Session,Contested=clip.Interrupted,
                            Cue=(float[])voice.Cells.Clone(),Prediction=prediction,ReplayShape=clip.ReplayShape};
                        clip.ReplayShape=null;
                        return VoiceResult.Recalled;
                    }
                    return VoiceResult.UnknownVoice;
                }
                return VoiceResult.UncertainFace;
            }
            if(!b.People.Contains(p)||!p.Owner||p.Vector==null||p.Engram.Pattern==null)return VoiceResult.MissingProfile;
            if(clip.HistoryReplay||clip.Rhythm!=0&&used.Any(x=>!x.Rejected&&Repeated(x.Rhythm,clip.Rhythm)&&
                (clip.Different==null||!clip.Different.Contains(x))))return VoiceResult.Repeat;
            // Freeze a replay decision at acquisition. A preceding decoder
            // job may also have completed while this ticket was waiting.
            if(clip.SpacingReplay||RepeatedCue(clip,true)){
                RememberCue(clip,p.Speaker,b.Attention.Recall.Session,true);
                return VoiceResult.Repeat;
            }
            // Decoding may finish after a trial has expired or been replaced.
            // Preserve the reservation made at capture time in either case.
            if(clip.Trial!=0&&(pending==null||clip.Trial!=trial))return VoiceResult.Inconclusive;
            if(pending!=null&&pending.Person==p){
                // A held-out observation is either a test or inconclusive.
                // Never feed it back into the mean or a competing prototype.
                if(clip.Trial==0||!clip.SeparatedFrom(pending.End)||pending.Contested||!clip.Reviewable||!clip.Distinct||!speech)
                    return VoiceResult.Inconclusive;
                if(!pending.Recorded){pending.Contested=true;return VoiceResult.Inconclusive;}
                // Hearing the cue again cannot validate itself. Leave the
                // original deadline in place for an independent observation.
                // Do not blacklist the cue's coarse rhythm. A different
                // utterance with the same cadence can still test this cue.
                if(clip.CueReplay)return VoiceResult.Repeat;
                if(clip.TimingConflict)return VoiceResult.WeakTiming;
                var comparison=p.Speaker.Review(pending.Cue,voice,pending.VisualError,
                    pending.Evidence==null?null:pending.Evidence.Speech,pending.Prediction);
                Flow.Compared(comparison);
                bool scored=comparison==VoiceComparison.Compatible||comparison==VoiceComparison.Conflicting;
                Remember(clip);lastPair=clip.At;CancelProbe();
                return scored?VoiceResult.Reviewed:VoiceResult.Inconclusive;
            }
            // A decoded word identifies content, not the visible speaker.
            // Missing timing and weak synchrony are both neutral. Neither
            // changes a prototype, starts a rival, or consumes pairing time.
            if(!clip.Measured)return VoiceResult.InsufficientTiming;
            // Replay detection still sees a distinctive excerpt. Only a
            // consistent one may support a new identity or change a mean.
            if(!clip.Distinct||clip.TimingConflict)return speech?VoiceResult.WeakTiming:VoiceResult.NoSpeech;
            double matchFloor=p.Speaker.Encounters<2?.68:Math.Max(.68,p.Speaker.Coherence-.18);
            double agreement=p.Speaker.Mean==null?0:FaceModel.Similarity(p.Speaker.Mean,voice.Cells);
            // Decoding may straddle expiry. Keep the bound at capture, and
            // also honor a prior check that finished while this clip waited.
            double floor=Math.Max(clip.VerifiedFloor,p.Speaker.VerifiedFloor);
            if(p.Speaker.Mean!=null&&floor>0&&agreement<Math.Max(matchFloor,floor))return VoiceResult.VerifiedMismatch;
            // An unseen talker is possible even when no other bird is visible.
            // Use the same independent check for every new or competing voice.
            if(agreement<matchFloor)return Consider(p,clip,voice);
            // Measure spacing from evidence actually used. Moving the clock
            // for each rejected fragment can starve a continuing speaker.
            if(clip.At-lastPair<7||clip.At-p.Speaker.Last<25){
                RememberCue(clip,p.Speaker,b.Attention.Recall.Session,true);
                return VoiceResult.Spacing;
            }
            p.Speaker.Learn(voice,clip.At,b.Traits.LearningRate);
            if(p.Speaker.Last==clip.At){
                Remember(clip);lastPair=clip.At;
                if(clip.Rhythm==0)p.Speaker.ClearShift();
            }
            if(candidate!=null&&candidate.Original!=p.Speaker.Mean)ForgetCandidate();
            return p.Speaker.Last==clip.At?VoiceResult.Learned:VoiceResult.Unchanged;
        }
    }
}
