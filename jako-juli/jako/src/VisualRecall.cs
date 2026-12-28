using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;

namespace Tunek
{
    // Measure separation on the acquisition clock only within one camera
    // series. Device uptime is never compared with the bird's age or saved.
    internal struct FaceCapture
    {
        readonly object stream;
        readonly double time;
        internal FaceCapture(object stream,double sample){
            this.stream=sample>=0&&SensoryTrace.Finite(sample)?stream:null;
            time=sample;
        }
        bool Shared(FaceCapture prior){return stream!=null&&stream==prior.stream;}
        internal bool Spaced(FaceCapture prior,double interval,double now,double previous){
            if(!(now>=previous))return false;
            return Shared(prior)?VisualClock.By(prior.time+interval,time):VisualClock.By(previous+interval,now);
        }
        internal FaceCapture Latest(FaceCapture prior){
            return Shared(prior)&&time<prior.time?prior:this;
        }
    }

    // A spatial population of orientation-selective cells, pooled over 28 x 28
    // input samples. No luminance, colour, pixel coordinates or crops survive.
    public sealed class VisualEngram
    {
        internal const int Width=112,Cells=4,Bins=8,Count=Cells*Cells*Bins,MinimumCells=6;
        public byte[] ProtectedWeights=new byte[0];
        public int Encounters,Tests;
        public double Last=-1000,Error;
        internal float[] Pattern;
        FaceCapture learned;
        // Empirical support bounds from the synthetic texture and noise tests.
        // These concern the orientation trace only, never the face matcher.
        const double CoherentGain=5,TexturePower=.02,TextureSupport=6;
        internal static float[] Encode(float[] planes,bool chromatic=false){
            int n=Width*Width;
            if(planes==null||planes.Length!=3*n)return null;
            var result=new float[Count];
            int occupied=0;
            for(int cell=0;cell<Cells*Cells;cell++){
                int start=cell*Bins;double sum=0;
                bool contested=false;
                // Adjacent samples can sit on extrema of fine stripes. Shift
                // both axes, then just one for diagonals. A speck alone must
                // not veto the retry. Only one grid ever contributes.
                for(int pass=0;pass<3;pass++){
                    if(pass!=0)Array.Clear(result,start,Bins);
                    double squares,self;
                    bool interior=PoolOrientations(planes,chromatic,cell,pass,result,out squares,out self);
                    if(!interior)continue;
                    sum=SupportedEnergy(result,start,squares,self,contested||pass==2);
                    if(sum>0)break;
                    contested=true;
                }
                if(sum==0){Array.Clear(result,start,Bins);continue;}
                if(sum>80)occupied++;
                for(int j=0;j<Bins;j++)result[start+j]=(float)((result[start+j]-sum/Bins)/(sum+80));
            }
            return occupied>=MinimumCells&&FaceModel.Similarity(result,result)>.015?FaceModel.Normalize(result):null;
        }
        static double SupportedEnergy(float[] result,int start,double squares,double self,bool denseOnly){
            double sum=0;for(int j=0;j<Bins;j++)sum+=result[start+j];
            if(sum==0)return 0;
            double power=0;
            for(int j=0;j<Bins;j++){double response=result[start+j]-sum/Bins;power+=response*response;}
            // A contested reading or an extra diagonal probe needs more
            // aligned evidence than one row of the 13 by 13 offset grid.
            const int row=Width/(2*Cells)-1;
            if(denseOnly)return power>row*self?sum:0;
            bool coherent=power>=CoherentGain*self;
            // An isolated spot can activate both sides of a derivative.
            // Two votes alone cannot exceed twice their own combined power.
            bool texture=power>2*self&&power>=TexturePower*(sum+80)*(sum+80)&&
                sum*sum>=TextureSupport*squares;
            return coherent||texture?sum:0;
        }
        static bool PoolOrientations(float[] planes,bool chromatic,int cell,int pass,float[] result,out double squares,out double self){
            const int n=Width*Width,span=Width/Cells;
            int left=cell%Cells*span,top=cell/Cells*span,start=cell*Bins;
            // Both taps of each derivative belong to the region whose
            // orientation survives into memory, including at a visible edge.
            // The original grid keeps its clamped edge taps. Both offset
            // grids sample only the interior, at even/even and even/odd sites.
            int firstX=left+(pass==0?1:2),firstY=top+(pass==1?2:1);
            int endX=pass==0?Math.Min(Width-1,left+span):left+span-1;
            int endY=pass==0?Math.Min(Width-1,top+span):top+span-1;
            squares=self=0;bool interior=false;
            for(int y=firstY;y<endY;y+=2)for(int x=firstX;x<endX;x+=2){
                int k=Math.Min(y,top+span-2)*Width+Math.Min(x,left+span-2);
                double dx=Light(planes,n,k+1)-Light(planes,n,k-1);
                double dy=Light(planes,n,k+Width)-Light(planes,n,k-Width);
                // A red/green or blue/yellow boundary can carry a stable
                // orientation even when its luminance contrast vanishes.
                // Keep the same pooled orientation representation and never
                // change the identity embedding or attach colours to a face.
                // Compare energy above each channel's own floor. Crossing
                // the colour threshold must not add a seven-unit jump.
                double excess=Math.Sqrt(dx*dx+dy*dy)-5;
                if(chromatic){
                    for(int channel=0;channel<2;channel++){
                        double gx=Opponent(planes,n,k+1,channel)-Opponent(planes,n,k-1,channel);
                        double gy=Opponent(planes,n,k+Width,channel)-Opponent(planes,n,k-Width,channel);
                        double contrast=Math.Sqrt(gx*gx+gy*gy)-12;
                        if(contrast>excess){dx=gx;dy=gy;excess=contrast;}
                    }
                }
                if(excess<=0)continue;
                if(x+1<left+span&&y+1<top+span)interior=true;
                double angle=Math.Atan2(dy,dx)*Bins/Math.PI;
                if(angle<0)angle+=Bins;
                int bin=(int)angle;
                double part=angle-bin,energy=Math.Min(80,excess);
                // Each gradient votes into two adjacent bins. Subtract its
                // uniform component before measuring its individual power.
                squares+=energy*energy;
                self+=energy*energy*((1-part)*(1-part)+part*part-1.0/Bins);
                result[start+bin%Bins]+=(float)(energy*(1-part));
                result[start+(bin+1)%Bins]+=(float)(energy*part);
            }
            return interior;
        }
        static double Light(float[] p,int n,int i){return .299*p[i]+.587*p[i+n]+.114*p[i+2*n];}
        static double Opponent(float[] p,int n,int i,int channel){
            return channel==0?.5*(p[i]-p[i+n]):.25*(2*p[i+2*n]-p[i]-p[i+n]);
        }
        // Use the same relative floor throughout acquisition, recall and
        // review. When power is concentrated in fewer than six regions,
        // normalizing the view must not promote the remaining noise floor.
        const double RelativePowerFloor=1e-7;
        internal static double MeanBandPower(float[] view,out double floor){
            floor=double.PositiveInfinity;
            if(view==null||view.Length!=Count)return 0;
            double sum=0,peak=0;
            for(int k=0;k<Count;k+=Bins){
                double power=BandPower(view,k);
                sum+=power;peak=Math.Max(peak,power);
            }
            // The peak only affects the detection floor. A strong outlier
            // must not lower the weight of independent, visible directions.
            floor=RelativePowerFloor*Math.Max(sum,MinimumCells*peak)/(Cells*Cells);
            return sum/(Cells*Cells);
        }
        static double BandPower(float[] view,int k){
            double power=0;
            for(int i=k;i<k+Bins;i++)power+=(double)view[i]*view[i];
            return power;
        }
        internal static int VisibleMask(float[] view){
            double floor;
            if(!(MeanBandPower(view,out floor)>0)||double.IsInfinity(floor))return 0;
            int mask=0;
            for(int k=0;k<Count;k+=Bins)
                if(BandPower(view,k)>floor)mask|=1<<(k/Bins);
            return mask;
        }
        static int Regions(int bits){
            int count=0;
            for(;bits!=0;bits&=bits-1)count++;
            return count;
        }
        internal static bool Usable(float[] view){
            if(view==null||view.Length!=Count||!(Math.Abs(FaceModel.Similarity(view,view)-1)<.001))return false;
            return Regions(VisibleMask(view))>=MinimumCells;
        }
        internal bool Valid(double now){
            return ProtectedWeights!=null&&ProtectedWeights.Length<=4096&&Encounters>=0&&Tests>=0&&
                Last>=-1000&&Last<=now&&Error>=0&&Error<=1&&
                (Encounters==0?ProtectedWeights.Length==0:ProtectedWeights.Length>0&&Last>=0);
        }
        internal void Unlock(){
            Pattern=null;learned=default(FaceCapture);
            if(Encounters==0)return;
            try{
                byte[] bytes=ProtectedData.Unprotect(ProtectedWeights,null,DataProtectionScope.CurrentUser);
                try{
                    if(bytes.Length!=Count*4)return;
                    var read=new float[Count];Buffer.BlockCopy(bytes,0,read,0,bytes.Length);
                    if(Math.Abs(FaceModel.Similarity(read,read)-1)<.001)Pattern=read;
                }finally{Array.Clear(bytes,0,bytes.Length);}
            }catch(CryptographicException){}
        }
        // An empty orientation band is unobserved, as in Complete. A cropped
        // view has already been normalized to unit length. Match its scale
        // to the shared part of the trace before learning a new direction.
        internal static float[] Integrate(float[] prior,float[] observation,double eta){
            int visible=VisibleMask(observation),seen=Regions(visible);
            if(seen<MinimumCells)return null;
            int remembered=VisibleMask(prior),known=Regions(remembered);
            int shared=remembered&visible;
            var next=(float[])observation.Clone();
            if(known==0){
                // Never seed a first trace with a below-floor direction.
                for(int k=0;k<Count;k+=Bins)
                    if((visible&(1<<(k/Bins)))==0)Array.Clear(next,k,Bins);
                return FaceModel.Normalize(next);
            }
            if(seen==Cells*Cells){
                // Keep the original full-view update, including recovery
                // of relative contrast after earlier incomplete views.
                for(int i=0;i<Count;i++)next[i]=(float)(prior[i]+eta*(observation[i]-prior[i]));
                return FaceModel.Normalize(next);
            }
            double before=0,incoming=0;
            for(int i=0;i<Count;i++)if((shared&(1<<(i/Bins)))!=0){
                before+=(double)prior[i]*prior[i];
                incoming+=(double)observation[i]*observation[i];
            }
            double scale=shared==0?0:Math.Sqrt(before/incoming),mixed=0;
            // No previous direction exists for a newly seen cell. Use the
            // mean energy per occupied cell instead of extrapolating from
            // one possibly very faint point of overlap.
            double initial=Math.Sqrt((double)seen/known);
            for(int i=0;i<Count;i++){
                int bit=1<<(i/Bins);
                if((bit&visible)==0)next[i]=prior[i];
                else if((bit&shared)==0)next[i]=(float)(initial*observation[i]);
                else{
                    next[i]=(float)(prior[i]+eta*(scale*observation[i]-prior[i]));
                    mixed+=(double)next[i]*next[i];
                }
            }
            // A direction change shortens the blend. Restore only the
            // common subspace so absent cells cannot gain from that loss.
            if(mixed>0){
                double correction=Math.Sqrt(before/mixed);
                for(int i=0;i<Count;i++)if((shared&(1<<(i/Bins)))!=0)next[i]=(float)(next[i]*correction);
            }
            return FaceModel.Normalize(next);
        }
        internal void Learn(float[] observation,double now,double rate,FaceCapture capture=default(FaceCapture)){
            if(!(now>=0&&rate>0)||double.IsInfinity(now)||double.IsInfinity(rate)||!capture.Spaced(learned,30,now,Last)||
                (Encounters>0&&Pattern==null)||!Usable(observation))return;
            double eta=Math.Min(.32,.24*rate/Math.Sqrt(1+.04*Encounters));
            var next=Integrate(Pattern,observation,eta);
            if(next==null)return;
            byte[] raw=new byte[4*Count];
            Buffer.BlockCopy(next,0,raw,0,raw.Length);
            try{ProtectedWeights=ProtectedData.Protect(raw,null,DataProtectionScope.CurrentUser);}
            catch(CryptographicException){return;}
            finally{Array.Clear(raw,0,raw.Length);}
            Pattern=next;Last=now;learned=capture;Encounters=Math.Min(1000000000,Encounters+1);
        }
    }

    // Session-only reconstruction. Only the camera can establish identity.
    // Neither the identity matcher nor the speech selector reads this circuit.
    internal sealed class VisualRecall
    {
        internal const double StrengthDecay=12,ErrorDecay=2.2;
        bool enabled;
        internal bool Enabled {
            get{return enabled;}
            set{if(!value)Clear();enabled=value;}
        }
        Person image,observed;
        object viewStream;
        int viewSeries;
        FaceCapture lastCapture;
        double lastView=-1000,at=-1000,confidence,errorAt=-1000,novelty;
        Dictionary<SoundLink,double> predictedBy;
        double cueEnd=double.NaN;
        int cueSeries;
        SpeakerTrace speakerCue;
        // A below-threshold check never reinstates a face or raises
        // anticipation. Keep only references and clocks. A valid partial
        // view may need a second, comparable view on this same track.
        sealed class Recheck {
            internal Person Person;
            internal SoundLink Link;
            internal double At,End,Exposure;
            internal int Series;
            internal object Track;
            internal float[] Expected;
            internal double FirstView,FirstSample,LastSample;
        }
        Recheck recheck;
        const double CheckSpan=3;
        internal void AmbiguousView(){
            recheck=null;
            CancelWait();
        }
        bool CheckCurrent(Bird b){
            return !b.Attention.Speaker.Enabled&&!b.Paused&&b.Action!=Act.Uyuyor&&b.Vitals.Alive&&
                recheck.Series==b.Attention.Language.CameraSeries&&b.ObservationTime>=recheck.At&&
                VisualClock.By(b.ObservationTime,recheck.At+CheckSpan)&&b.People.Contains(recheck.Person)&&
                (recheck.Expected==null||b.ObservationTime>=lastView&&
                    CameraTimeline.WithinSight(b.ObservationTime,recheck.FirstView))&&
                recheck.Person.Vector!=null&&recheck.Person.Engram.Pattern!=null&&
                recheck.Person.SoundLinks.Contains(recheck.Link)&&recheck.Link.LastExposure==recheck.Exposure;
        }
        Recheck CheckView(Bird b,Person seen,float[] edges,double first,double sampledAt,object track){
            if(recheck==null)return null;
            var trial=recheck;bool current=CheckCurrent(b);recheck=null;
            if(!current||b.ObservationTime<=trial.At||!(first>trial.End&&sampledAt>=first&&
                VisualClock.By(sampledAt,trial.End+CheckSpan))||!VisualEngram.Usable(edges))return null;
            if(trial.Expected!=null&&(seen!=trial.Person||track!=trial.Track||b.ObservationTime<=lastView||
                sampledAt<=trial.LastSample||!CameraTimeline.WithinSight(sampledAt,trial.FirstSample)))return null;
            double mismatch=1;
            var expected=trial.Expected??trial.Person.Engram.Pattern;
            if(seen!=trial.Person||CompareVisible(expected,edges,out mismatch)){
                trial.Link.Review(mismatch,1,b.ObservationTime);
                return null;
            }
            if(track==null)return null;
            if(trial.Expected==null){
                // Learn replaces the array below. Never compare the next
                // view with cells that this visit has just taught us.
                trial.Expected=expected;trial.Track=track;
                trial.FirstView=b.ObservationTime;trial.FirstSample=sampledAt;
            }
            trial.LastSample=sampledAt;
            return trial;
        }
        // The first usable view can teach vision even if it does not overlap
        // the prediction. In that case detach the original prediction from the
        // new visual activity until the first comparable view on this track.
        sealed class WaitingView {
            internal object Track;
            internal double First,FirstSample,LastSample;
            internal bool Independent;
            internal float[] Expected;
            internal Dictionary<SoundLink,double> Words;
            internal SpeakerTrace Voice;
            internal double CueAt,Confidence;
        }
        WaitingView waiting;
        internal int Session {get;private set;}
        internal float[] Activity {get;private set;}
        internal void Clear(){
            Session++;
            viewStream=null;lastCapture=default(FaceCapture);
            recheck=null;
            waiting=null;image=observed=null;Activity=null;confidence=novelty=0;predictedBy=null;speakerCue=null;
            lastView=at=errorAt=-1000;
        }
        internal double Strength(double now){
            return !Enabled||now<at||image==null?0:confidence*Math.Exp(-(now-at)/StrengthDecay);
        }
        internal double Surprise(double now){
            return !Enabled||now<errorAt?0:novelty*Math.Exp(-(now-errorAt)/ErrorDecay);
        }
        internal void RecordError(Person person,double mismatch,double observedAt,double gain,TrialError trial=null){
            var engram=person.Engram;
            TrialError.Observe(trial,mismatch,16,ref engram.Tests,ref engram.Error);
            // A late decoder result must neither restart the transient nor
            // overwrite a more recent observation.
            if(observedAt>=errorAt){novelty=mismatch*gain;errorAt=observedAt;}
        }
        internal double Anticipation(double now){
            return (predictedBy==null&&speakerCue==null)||Activity==null?0:Strength(now);
        }
        bool WordTrial {get{return predictedBy!=null||waiting!=null&&waiting.Words!=null;}}
        void CheckSource(Bird b){
            bool voice=speakerCue!=null||waiting!=null&&waiting.Voice!=null;
            if(cueSeries!=b.Attention.Language.CameraSeries||
                (b.Attention.Speaker.Enabled?WordTrial:voice))DropPrediction();
        }
        internal void Fade(Bird b){
            b.Attention.Speaker.Expire(b);
            if(recheck!=null&&!CheckCurrent(b))recheck=null;
            CheckSource(b);
            if(waiting!=null&&(b.ObservationTime<lastView||!CameraTimeline.WithinSight(b.ObservationTime,lastView)||
                !b.People.Contains(observed)||observed.Vector==null))CancelWait();
            if(waiting!=null&&!CameraTimeline.WithinSight(b.ObservationTime,waiting.First))DropPrediction();
            if(image!=null&&(!b.People.Contains(image)||Strength(b.ObservationTime)<.01)){
                image=null;Activity=null;predictedBy=null;speakerCue=null;
            }
        }
        // The same stored pattern is driven bottom-up by a confirmed view
        // or top-down by a learned cue. The two signals never train one another.
        void Reinstate(Person p,double now,double gain,Dictionary<SoundLink,double> expected,float[] sensory){
            recheck=null;
            waiting=null;image=p;at=now;confidence=gain;predictedBy=expected;speakerCue=null;
            var pattern=p.Engram.Pattern;
            if(pattern==null){Activity=null;return;}
            if(Activity==null)Activity=new float[VisualEngram.Count];
            Complete(pattern,sensory,gain,Activity);
        }
        // Rank-one recurrent population W = p p^T per confirmed identity.
        // Project and expand without ever persisting a dense biometric matrix.
        // Visible cells clamp the input. Missing cells receive only the
        // reconstruction supported by the other cells and the cue.
        internal static void Complete(float[] pattern,float[] sensory,double cue,float[] cells){
            int visible=VisualEngram.VisibleMask(sensory);
            Array.Clear(cells,0,cells.Length);
            for(int k=0;k<cells.Length;k+=VisualEngram.Bins)
                if((visible&(1<<(k/VisualEngram.Bins)))!=0)Array.Copy(sensory,k,cells,k,VisualEngram.Bins);
            for(int pass=0;pass<6;pass++){
                double support=Life.Unit(.52*cue+.48*FaceModel.Similarity(pattern,cells));
                for(int k=0;k<cells.Length;k+=VisualEngram.Bins){
                    if((visible&(1<<(k/VisualEngram.Bins)))!=0)continue;
                    for(int i=k;i<k+VisualEngram.Bins;i++)cells[i]=(float)(support*pattern[i]);
                }
            }
        }
        // Compare directions within each shared region. A local lighting
        // change can rescale one region without rotating its edges. Never
        // fill a missing region from the prediction before measuring error.
        // Synthetic faint-stripe and residual sweeps bound the power floor.
        // A band reaches unit weight at a quarter of the view's RMS amplitude.
        const double FullVotePower=1.0/16;
        internal static bool CompareVisible(float[] expected,float[] observed,out double mismatch){
            mismatch=0;
            if(expected==null||observed==null||expected.Length!=VisualEngram.Count||observed.Length!=VisualEngram.Count)
                return false;
            double firstFloor,secondFloor;
            double first=VisualEngram.MeanBandPower(expected,out firstFloor);
            double second=VisualEngram.MeanBandPower(observed,out secondFloor);
            if(!(first>0&&second>0)||double.IsInfinity(first)||double.IsInfinity(second))return false;
            int shared=0;double support=0,agreement=0;
            for(int k=0;k<expected.Length;k+=VisualEngram.Bins){
                double a=0,b=0,c=0;
                for(int i=k;i<k+VisualEngram.Bins;i++){
                    double x=expected[i],y=observed[i];a+=x*x;b+=y*y;c+=x*y;
                }
                // Compare each band's strength to its own view, including
                // nonoverlapping regions. A tiny residue alone cannot turn
                // a disjoint view into a corroborating observation.
                if(a<=firstFloor||b<=secondFloor)continue;
                double power=Math.Min(a/first,b/second);
                double weight=Math.Min(1,power/FullVotePower);
                shared++;support+=weight;
                agreement+=weight*(c/Math.Sqrt(a*b));
            }
            if(shared<VisualEngram.MinimumCells)return false;
            mismatch=Life.Unit(.5*(1-agreement/support));return true;
        }
        void DropPrediction(){
            if(waiting!=null&&waiting.Expected!=null)waiting=null;
            if(predictedBy==null&&speakerCue==null)return;
            predictedBy=null;speakerCue=null;image=null;Activity=null;
        }
        void CancelWait(){
            if(waiting==null)return;
            waiting=null;DropPrediction();
        }
        internal void See(Bird b,Person p,float[] identity,float[] edges,double sampledAt=double.NaN,object track=null,
            double? candidateStart=null){
            if(!Enabled||b.Paused||b.Action==Act.Uyuyor||p.Vector==null||!b.People.Contains(p)||
                identity==null||identity.Length!=p.Vector.Length||!(FaceModel.Similarity(identity,p.Vector)>=.58)){
                recheck=null;CancelWait();return;
            }
            double now=b.ObservationTime;
            // Both stamps come from the monotonic acquisition clock. Bird
            // time measures decay, never the order of microphone and camera.
            // A late frame can still teach vision without reviewing the cue.
            double first=candidateStart??sampledAt;
            var deferredCheck=CheckView(b,p,edges,first,sampledAt,track);
            CheckSource(b);
            if(WordTrial&&!(cueEnd>=0&&first>cueEnd&&sampledAt>=first&&!double.IsInfinity(sampledAt)))DropPrediction();
            // Decode lag can turn a short interruption into a new visit or
            // conceal a real one. Keep the delivery clock for cue decay.
            if(viewStream==null||viewSeries!=b.Attention.Language.CameraSeries){
                viewSeries=b.Attention.Language.CameraSeries;viewStream=new object();
            }
            var capture=new FaceCapture(viewStream,sampledAt);
            // The first vote ended the absence. The later confirming vote
            // supplies the edges, so only its time can date their learning.
            var onset=first>=0&&first<=sampledAt?new FaceCapture(viewStream,first):capture;
            bool independent=p!=observed||onset.Spaced(lastCapture,8,now,lastView);
            lastCapture=p==observed?capture.Latest(lastCapture):capture;
            double firstView=double.NaN;
            if(waiting!=null){
                var hold=waiting;
                bool unstamped=double.IsNaN(hold.FirstSample)&&double.IsNaN(sampledAt);
                bool sameVisit=p==observed&&track==hold.Track&&now>lastView&&CameraTimeline.WithinSight(now,lastView);
                bool continuous=sameVisit&&(unstamped||sampledAt>hold.LastSample&&
                    CameraTimeline.WithinSight(sampledAt,hold.LastSample));
                if(!continuous){
                    // A missing stamp breaks cross-sensory timing. Preserve
                    // just the unused first view on the same confirmed track.
                    if(sameVisit&&track!=null&&(double.IsNaN(sampledAt)||double.IsNaN(hold.LastSample)))
                        independent=hold.Independent;
                    CancelWait();
                }
                else{
                    // A continuous visit still has just one first observation.
                    // A prediction, however, cannot extend its deadline by
                    // receiving more unusable frames.
                    independent=hold.Independent;firstView=hold.FirstSample;hold.LastSample=sampledAt;
                    if(!CameraTimeline.WithinSight(now,hold.First)||!unstamped&&!CameraTimeline.WithinSight(sampledAt,firstView))
                        DropPrediction();
                }
            }
            if(!VisualEngram.Usable(edges)){
                if(image!=p&&(predictedBy!=null||speakerCue!=null)){
                    if(speakerCue!=null)b.Attention.Speaker.ConfirmView(b,p,1,sampledAt);
                    DropPrediction();
                }
                if(waiting==null&&(independent||predictedBy!=null||speakerCue!=null))
                    waiting=new WaitingView{Track=track,First=now,FirstSample=sampledAt,LastSample=sampledAt,Independent=independent};
                observed=p;lastView=now;return;
            }
            var prior=waiting!=null&&waiting.Expected!=null?waiting:null;
            var words=prior==null?predictedBy:prior.Words;
            var voice=prior==null?speakerCue:prior.Voice;
            var expected=prior==null?Activity:prior.Expected;
            double start=prior==null?at:prior.CueAt;
            double gain=prior==null?Strength(now):prior.Confidence*Math.Exp(-(now-start)/StrengthDecay);
            WaitingView keep=null;
            if(image!=null&&b.People.Contains(image)&&
                ((words!=null&&words.Keys.All(image.SoundLinks.Contains))||
                (voice!=null&&b.Attention.Speaker.Enabled&&voice==image.Speaker))&&
                expected!=null&&now>start&&gain>.10){
                // Score the prediction before the observation can modify the trace.
                double mismatch=1;
                bool comparable=image!=p||CompareVisible(expected,edges,out mismatch);
                if(comparable){
                    if(voice!=null)b.Attention.Speaker.ConfirmView(b,p,mismatch,sampledAt,firstView,gain);
                    else{
                        RecordError(image,mismatch,now,gain);
                        foreach(var cause in words)cause.Key.Review(mismatch,cause.Value,now);
                    }
                }else if(sampledAt>=0&&!double.IsInfinity(sampledAt)){
                    keep=waiting??new WaitingView{Track=track,First=now,FirstSample=sampledAt,LastSample=sampledAt};
                    if(prior==null){
                        keep.Expected=Activity;Activity=null;
                        keep.Words=words;keep.Voice=voice;keep.CueAt=at;keep.Confidence=confidence;
                    }
                    // The independent visual observation is consumed below.
                    keep.Independent=false;
                }
            }else if(speakerCue!=null||p!=observed){
                // Identity changed before the pending voice could be checked.
                if(!p.Owner)b.Attention.Speaker.ConfirmView(b,p,1,sampledAt);
            }
            if(independent||p.Engram.Pattern==null)p.Engram.Learn(edges,now,b.Traits.LearningRate,capture);
            observed=p;lastView=now;Reinstate(p,now,1,null,edges);
            waiting=keep;recheck=deferredCheck;
        }
        internal Person VoiceCue(Bird b,double captured,SpeechPrint print){
            VoiceConfidence.Sample unused;
            return VoiceCue(b,captured,print,out unused);
        }
        internal Person VoiceCue(Bird b,double captured,SpeechPrint print,out VoiceConfidence.Sample prediction){
            prediction=default(VoiceConfidence.Sample);
            if(!Enabled||!b.Attention.Speaker.Enabled||b.Paused||b.Action==Act.Uyuyor||b.PersonSeen||
                b.VisiblePerson!=null||captured<=at||captured>b.ObservationTime||b.ObservationTime-captured>3||
                (speakerCue!=null&&captured-at<7))return null;
            var p=b.People.FirstOrDefault(x=>x.Owner&&x.Vector!=null&&x.Engram.Pattern!=null);
            if(p==null)return null;
            double support=p.Speaker.RecallEvidence(print,captured,b.Traits.Retention,out prediction);
            if(support<=0)return null;
            Reinstate(p,captured,support,null,null);
            speakerCue=p.Speaker;cueSeries=b.Attention.Language.CameraSeries;
            speakerCue.Recalls=Math.Min(1000000000,speakerCue.Recalls+1);
            return p;
        }
        internal void Cue(Bird b,double captured,double soundEnd,int number){
            Cue(b,captured,soundEnd,new[]{number});
        }
        internal void Cue(Bird b,double captured,double soundEnd,int[] numbers){
            double now=b.ObservationTime;
            if(!Enabled||b.Attention.Speaker.Enabled||b.Paused||b.Action==Act.Uyuyor||b.PersonSeen||b.VisiblePerson!=null||
                captured<=at||now<captured||now-captured>3||numbers.Length==0)return;
            const double minimum=.12;
            double best=0,second=0,floor=0;Person winner=null;
            Dictionary<SoundLink,double> candidates=null;
            var heard=new HashSet<int>(numbers);
            if(recheck!=null&&captured>recheck.At&&(heard.Count!=1||!heard.Contains(recheck.Link.Number)||
                captured>recheck.At+CheckSpan))recheck=null;
            foreach(var p in b.People){
                // A familiar voice without a visual trace still competes.
                // Otherwise the first profile with an image wins a shared cue.
                if(p.Vector==null)continue;
                double input=0,lower=minimum;Dictionary<SoundLink,double> signals=null;
                foreach(var link in p.SoundLinks){
                    if(link.Pairings<2||!heard.Contains(link.Number)||link.Updated>=captured)continue;
                    double after;
                    double signal=link.RecallSignal(b,captured,out after);
                    input=Math.Max(input,signal);
                    if(signal<minimum)continue;
                    lower=Math.Max(lower,after);
                    if(signals==null)signals=new Dictionary<SoundLink,double>();
                    signals.Add(link,signal);
                }
                if(input>best){second=best;best=input;winner=p;candidates=signals;floor=lower;}
                else second=Math.Max(second,input);
            }
            if(winner==null||winner.Engram.Pattern==null)return;
            if(best<minimum){
                // Only a separately heard cue with a fresh pairing may be
                // checked. Compare unpenalized associations too, so an old
                // error cannot conceal a competing person's evidence.
                if(heard.Count!=1||predictedBy!=null||speakerCue!=null||recheck!=null||
                    !(soundEnd>=0)||double.IsInfinity(soundEnd)||second>0&&best-second<.10)return;
                int number=heard.First();
                var link=winner.SoundLinks.First(x=>x.Number==number);
                double basis=link.Association(b,captured);
                if(basis<minimum||b.People.Any(p=>p!=winner&&p.Vector!=null&&p.SoundLinks.Any(x=>
                    x.Number==number&&x.Updated<captured&&basis-x.Association(b,captured)<.10)))return;
                if(link.TakeReview(b,captured))
                    recheck=new Recheck{Person=winner,Link=link,At=captured,End=soundEnd,
                        Series=b.Attention.Language.CameraSeries,Exposure=link.LastExposure};
                return;
            }
            if(best-second<.10)return;
            // Keep the same winner and gain. Freeze responsibility before
            // seeing the outcome. Only cues within one contrary observation
            // of the lead share the review. Sum in signal order for stability.
            var causes=new Dictionary<SoundLink,double>();
            double total=0;
            foreach(var pair in candidates.OrderBy(x=>x.Value)){
                double weight=best>floor?pair.Value-floor:(pair.Value==best?1:0);
                if(weight<=0)continue;
                causes.Add(pair.Key,weight);total+=weight;
            }
            if(predictedBy!=null&&captured-at<3&&predictedBy.Keys.Any(causes.ContainsKey))return;
            foreach(var link in causes.Keys.ToArray())causes[link]/=total;
            Reinstate(winner,captured,best-second,causes,null);
            cueEnd=soundEnd;cueSeries=b.Attention.Language.CameraSeries;
        }
    }
}
