using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace Tunek
{
    // Half-open capture intervals. The first conflicting image ends a view.
    internal struct ViewInterval
    {
        internal double From,Until;
    }

    // Camera comparisons need both original clip boundaries. The
    // duration alone cannot reconstruct the first from the last.
    internal struct DeviceClip
    {
        readonly WordClock? samples;
        internal readonly double Start,End,Duration;
        internal DeviceClip(WordClock clock){
            samples=clock;
            double start,end;
            bool valid=clock.TryClip(out start,out end);
            Start=valid?start:double.NaN;End=valid?end:double.NaN;
            Duration=valid?clock.Duration:0;
        }
        // Direct measurements without a microphone queue retain their
        // original sub-sample precision and strict inclusion boundaries.
        internal DeviceClip(double end,double duration){
            samples=null;Start=end-duration;End=end;Duration=duration;
        }
        internal double Onset(double offset){
            if(offset==0)return Start;
            return samples.HasValue?samples.Value.CapturedAt(offset):End-(Duration-offset);
        }
    }

    // One clip on either the simulation or the device time axis. No waveform.
    internal struct WordClock
    {
        readonly double first,duration,deliveredAt,startDelay,endDelay;
        // A hardware timestamp and an integral number of timer ticks per
        // sample allow one subtraction before the conversion to seconds.
        // Keep the original route for clocks without that information.
        readonly long deviceTick,frequency;
        internal WordClock(long tick,long rate,int queued,double tail,double seconds)
            :this(tick/(double)rate,queued,tail,seconds){
            if(rate<=0||tick<0)throw new ArgumentOutOfRangeException("timer");
            if(rate%Acoustics.Rate==0){deviceTick=tick;frequency=rate;}
        }
        internal WordClock(double delivered,int queued,double tail,double seconds){
            deviceTick=frequency=0;
            duration=seconds;
            double suffix=queued+Math.Round(tail*Acoustics.Rate);
            double length=Math.Round(seconds*Acoustics.Rate);
            // Word positions stay on the original sample grid. To compare
            // against a visual observation, retain the phase of delivery
            // and subtract each total delay just once.
            first=Math.Round(delivered*Acoustics.Rate)-suffix-length;
            deliveredAt=delivered;
            startDelay=(suffix+length)/Acoustics.Rate;
            endDelay=suffix/Acoustics.Rate;
            if(queued<0||!(tail>=0)||double.IsInfinity(delivered))first=double.NaN;
        }
        internal double Duration {get{return duration;}}
        double DeviceBoundary(double delay,double offset,double fallback){
            return DeviceBoundary(deviceTick,frequency,delay,offset,fallback);
        }
        internal static double DeviceBoundary(long deviceTick,long frequency,double delay,double offset,double fallback){
            if(frequency<=0||frequency%Acoustics.Rate!=0)return fallback;
            double ticks=Math.Round(delay*frequency),part=Math.Round(offset*frequency);
            // Never snap a decoder position to the timer. The delay and
            // offset must both be losslessly representable on this grid.
            if(!(ticks>=0&&ticks<=9007199254740991.0&&part>=0&&part<=ticks&&
                ticks/frequency==delay&&part/frequency==offset))return fallback;
            return (deviceTick-((long)ticks-(long)part))/(double)frequency;
        }
        internal double CapturedAt(double offset){
            // Preserve a decoder's fractional offset. Recover an integer
            // only when it round-trips exactly to the given sample time.
            double samples=offset*Acoustics.Rate,nearest=Math.Round(samples);
            double time=deliveredAt-Delay(nearest/Acoustics.Rate==offset?nearest:samples);
            return DeviceBoundary(startDelay,offset,time);
        }
        internal double EndOf(HeardWord word){
            if(!(word.Start>=0&&word.End>word.Start))return double.NaN;
            return SampleEnd(word.End);
        }
        // A measured end can date a repetition even if its onset was
        // omitted. Require a completed clip before trusting this weaker
        // timestamp. Speaker overlap and token order still need EndOf.
        internal double HearingEnd(HeardWord word,double now){
            if(!double.IsNaN(word.Start))return EndOf(word);
            double start,end;
            if(!TryClip(out start,out end)||!VisualClock.By(end,now)||
                !(Math.Round(word.End*Acoustics.Rate)>0))return double.NaN;
            return SampleEnd(word.End);
        }
        // A measured end can locate a visible mention even if the decoder
        // omitted the onset. It cannot establish full speaker coverage.
        internal double SampleEnd(double offset){
            if(!(offset>0&&offset<=duration))return double.NaN;
            double end=first+Math.Round(offset*Acoustics.Rate);
            return end>=0?end/Acoustics.Rate:double.NaN;
        }
        internal bool TryClip(out double start,out double end){
            start=DeviceBoundary(startDelay,0,deliveredAt-startDelay);
            end=DeviceBoundary(endDelay,0,deliveredAt-endDelay);
            if(start<0&&VisualClock.By(0,start))start=0;
            return first>=0&&start>=0&&end>start&&!double.IsInfinity(end);
        }
        // At long uptimes the subtraction can already round the boundary
        // forward. Check a borderline sighting against the original delay
        // as well, so the comparison cannot add a second rounding step.
        bool ByBoundary(double sight,double delay){
            double edge=DeviceBoundary(delay,0,deliveredAt-delay);
            if(sight<=edge)return true;
            if(!VisualClock.By(sight,edge))return false;
            double tick=BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(deliveredAt)+1)-deliveredAt;
            return (sight-deliveredAt)+delay<=tick+VisualClock.RoundingAllowance(delay);
        }
        internal bool ByStart(double sight){return ByBoundary(sight,startDelay);}
        internal bool ByEnd(double sight){return ByBoundary(sight,endDelay);}
        // The end of a word is measured in the clip, not at decoder delivery.
        // Visual and bodily evidence both use the unshared part of a word.
        double CoreSamples(HeardWord word,double now){
            double start,end;
            if(!TryClip(out start,out end)||!VisualClock.By(end,now)||
                !(word.End>0&&word.End<=duration)||
                !double.IsNaN(word.Start)&&!(word.Start>=0&&word.Start<word.End))return 0;
            double samples=Math.Round(word.End*Acoustics.Rate);
            if(word.CoreEndSample.HasValue)samples=Math.Min(samples,word.CoreEndSample.Value);
            if(!double.IsNaN(word.Start)&&samples<=Math.Round(word.Start*Acoustics.Rate))return 0;
            return samples;
        }
        // A shared suffix can cross the repetition boundary even though
        // the last sample attributable to this word did not. Compare that
        // sample on the same clock as LastEvidence. Leave the decoder's
        // original end intact for the lexical trace and speaker coverage.
        internal double CoreEnd(HeardWord word,double now){
            double samples=CoreSamples(word,now);
            return samples>0?(first+samples)/Acoustics.Rate:double.NaN;
        }
        double Delay(double samples){return (Math.Round(startDelay*Acoustics.Rate)-samples)/Acoustics.Rate;}
        // An unknown end and a measured end outside the window are distinct.
        internal double AgeAtIntake(HeardWord word,double opened,double tick,double window){
            double samples=CoreSamples(word,opened);
            if(samples<=0)return double.NaN;
            double delay=Delay(samples);
            if(!ByBoundary(tick-window,delay))return double.PositiveInfinity;
            return Math.Min(window,Math.Max(0,(tick-deliveredAt)+delay));
        }
        internal bool DuringView(HeardWord word,double since,double now,ViewInterval[] intervals=null){
            return CompletionView(word,since,now,intervals)>=0;
        }
        // Eligible views are disjoint, in capture order. Keep the index
        // of the interval containing the last attributable sample so two
        // mentions can be compared on exactly the same clock.
        internal int CompletionView(HeardWord word,double since,double now,ViewInterval[] intervals){
            double samples=CoreSamples(word,now);
            return samples>0?ViewIndex(samples,samples,since,intervals):-1;
        }
        // Completion during a clear view can identify a feature. A word
        // already under way when the view breaks cannot do that, but it
        // still prevents treating this view as one without that word.
        internal bool PossibleMention(HeardWord word,double now,ViewInterval[] intervals,double since=0){
            if(intervals!=null&&intervals.Length==0)return false;
            double samples=CoreSamples(word,now);
            if(samples<=0){
                double start,end;
                if(!TryClip(out start,out end)||!VisualClock.By(end,now))return true;
                // A row clipped at the recording boundary may still have
                // a measured acoustic range. It cannot certify completion.
                double length=Math.Round(duration*Acoustics.Rate);
                if(word.CoreStartSample.HasValue&&word.CoreEndSample.HasValue&&word.CoreStartSample.Value>=0&&
                    word.CoreEndSample.Value>word.CoreStartSample.Value&&word.CoreEndSample.Value<=length)
                    return OverlapsView(word.CoreStartSample.Value,word.CoreEndSample.Value,since,intervals);
                return OverlapsView(0,length,since,intervals);
            }
            double onset=double.IsNaN(word.Start)?0:Math.Round(word.Start*Acoustics.Rate);
            if(word.CoreStartSample.HasValue)onset=Math.Max(onset,word.CoreStartSample.Value);
            return OverlapsView(onset<samples?onset:0,samples,since,intervals);
        }
        bool OverlapsView(double onset,double finish,double since,ViewInterval[] intervals){
            return ViewIndex(onset,finish,since,intervals)>=0;
        }
        int ViewIndex(double onset,double finish,double since,ViewInterval[] intervals){
            double last=Delay(finish);
            if(!ByBoundary(since,last))return -1;
            if(intervals==null)return 0;
            double first=onset==finish?last:Delay(onset);
            for(int i=0;i<intervals.Length;i++){
                var interval=intervals[i];
                if(interval.Until>since&&interval.Until>interval.From&&
                    ByBoundary(interval.From,last)&&!ByBoundary(interval.Until,first))return i;
            }
            return -1;
        }
        // A missing word is not a measured absence. It can only disqualify
        // a visual comparison where its end could have been heard. Use the
        // same half-open camera intervals and audio sample grid as mentions.
        internal bool CouldCoverGap(double[] ends,double now,ViewInterval[] intervals,double since=0,int[] starts=null){
            if(intervals!=null&&intervals.Length==0)return false;
            double start,end;
            if(!TryClip(out start,out end)||!VisualClock.By(end,now))return true;
            if(starts!=null&&starts.Length!=ends.Length)return true;
            for(int i=0;i<ends.Length;i++){
                double offset=ends[i];
                if(!(offset>0&&offset<=duration))return true;
                double samples=Math.Round(offset*Acoustics.Rate);
                if(starts!=null&&(starts[i]<0||starts[i]>=samples))return true;
                if(samples<=0||OverlapsView(starts==null?samples:starts[i],samples,since,intervals))return true;
            }
            return false;
        }
        internal static double Interval(double end,double previous){
            double start=Math.Round(previous*Acoustics.Rate);
            // Legacy clocks can have sub-sample precision. Don't round
            // their previous exposure onto a grid it never came from.
            if(start/Acoustics.Rate!=previous)return end-previous;
            return (Math.Round(end*Acoustics.Rate)-start)/Acoustics.Rate;
        }
    }

    public sealed class Hearing : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, Pack=2)] struct Format {public ushort Tag,Channels;public uint Rate,Bytes;public ushort Align,Bits,Extra;}
        [StructLayout(LayoutKind.Sequential)] struct Header {public IntPtr Data;public uint Length,Recorded;public UIntPtr User;public uint Flags,Loops;public IntPtr Next;public UIntPtr Reserved;}
        [DllImport("winmm.dll")]static extern uint waveInOpen(out IntPtr h,uint device,ref Format format,IntPtr callback,IntPtr instance,uint flags);
        [DllImport("winmm.dll")]static extern uint waveInPrepareHeader(IntPtr h,IntPtr header,int size);
        [DllImport("winmm.dll")]static extern uint waveInUnprepareHeader(IntPtr h,IntPtr header,int size);
        [DllImport("winmm.dll")]static extern uint waveInAddBuffer(IntPtr h,IntPtr header,int size);
        [DllImport("winmm.dll")]static extern uint waveInStart(IntPtr h);
        [DllImport("winmm.dll")]static extern uint waveInReset(IntPtr h);
        [DllImport("winmm.dll")]static extern uint waveInClose(IntPtr h);
        internal const int Samples=640,PhraseLimit=6*Acoustics.Rate;
        // The last device window can straddle the nominal split point.
        internal const int MaximumClip=PhraseLimit+Samples-1;
        readonly int headerSize=Marshal.SizeOf(typeof(Header));
        readonly List<IntPtr> headers=new List<IntPtr>();
        readonly List<short> phrase=new List<short>();
        readonly Queue<short> lead=new Queue<short>(3*Samples);
        double floor=85;
        readonly short[] data=new short[Samples],window=new short[Samples];
        IntPtr handle;
        int next,silence,pending,pendingSplit;
        public DateTime LastBuffer {get;private set;}
        internal long LastReceipt {get;private set;}
        internal double LastTimedAt=double.NegativeInfinity;
        internal void NoteBuffer(int samples,DateTime utc,long tick,double acquired,bool timely){
            if(samples<=0||tick<=LastReceipt)return;
            LastReceipt=tick;LastBuffer=utc;
            LastTimedAt=timely?acquired:double.NegativeInfinity;
        }
        internal bool Activity {get;private set;}
        // Alternating signal level already computed by the segmenter.
        internal double DisplayRms {get;private set;}
        internal double TailSeconds {get;private set;}
        internal double BlockEnd {get;private set;}
        double deliveredAt,deviceDeliveredAt,lastDrain=double.NaN;
        long hardwareTick,hardwareRate;
        int queuedSamples;
        bool listening;
        int buffersBeforeListening;
        double lastWindowEnd=double.NaN;
        bool lastWindowVoiced;
        internal bool? WindowActivity(double now){
            // Completing a partly filled analysis window can require one more
            // device packet. After that interval the last vote is stale.
            if(!(now>=lastWindowEnd&&VisualClock.By(now,lastWindowEnd+2*Samples/(double)Acoustics.Rate)))return null;
            return lastWindowVoiced;
        }
        internal void BeginBlock(double deviceTime,double simulationTime,int remaining){
            hardwareTick=hardwareRate=0;
            deviceDeliveredAt=deviceTime;
            BlockEnd=deviceTime-remaining/(double)Acoustics.Rate;
            deliveredAt=simulationTime;queuedSamples=remaining;
        }
        internal WordClock Timing(double duration){return new WordClock(deliveredAt,queuedSamples,TailSeconds,duration);}
        internal void BeginTimedBlock(long tick,long rate,double simulationTime,int remaining){
            BeginBlock(tick/(double)rate,simulationTime,remaining);
            hardwareTick=tick;hardwareRate=rate;
            BlockEnd=WindowEnd(0);
        }
        // Subtract the entire sample suffix once, even if a packet spans
        // two windows. The strict lower edge still excludes future votes.
        double WindowEnd(int remaining){
            double delay=(queuedSamples+(double)remaining)/Acoustics.Rate;
            return WordClock.DeviceBoundary(hardwareTick,hardwareRate,delay,0,deviceDeliveredAt-delay);
        }
        internal WordClock DeviceTiming(double duration){
            return hardwareRate==0?new WordClock(deviceDeliveredAt,queuedSamples,TailSeconds,duration):
                new WordClock(hardwareTick,hardwareRate,queuedSamples,TailSeconds,duration);
        }
        internal bool BeginDrain(double now,int ready,int capacity){
            // An empty poll says nothing about when audio was captured. Even
            // a full ring cannot account for a longer interval than its PCM.
            if(ready==0)return false;
            bool continuous=double.IsNaN(lastDrain)||now>=lastDrain&&
                VisualClock.By(now,lastDrain+capacity*Samples/(double)Acoustics.Rate);
            lastDrain=now;
            if(!continuous){Discard();LastTimedAt=double.NegativeInfinity;}
            return continuous;
        }
        internal int UnusablePrefix(bool accept,int ready,int capacity,bool gap){
            if(!accept){
                listening=false;lastWindowEnd=double.NaN;buffersBeforeListening=0;
                return ready;
            }
            if(!listening||gap){
                // The ready FIFO predates the boundary. If the ring was not
                // full, the driver might already be writing the next header.
                buffersBeforeListening=Math.Min(capacity,ready+1);
                lastWindowEnd=double.NaN;
            }
            listening=true;
            int skip=Math.Min(ready,buffersBeforeListening);
            buffersBeforeListening-=skip;
            return skip;
        }
        public bool Active {get{return handle!=IntPtr.Zero;}}
        static void Result(uint rc){if(rc!=0)throw new InvalidOperationException("Windows mikrofon hatası ("+rc+").");}
        public void Open()
        {
            if(Active)return;
            var fmt=new Format {Tag=1,Channels=1,Rate=16000,Bytes=32000,Align=2,Bits=16};
            Result(waveInOpen(out handle,unchecked((uint)-1),ref fmt,IntPtr.Zero,IntPtr.Zero,0));
            try{
                for(int i=0;i<8;i++){
                    var h=new Header {Data=Marshal.AllocHGlobal(Samples*2),Length=Samples*2};
                    IntPtr p=Marshal.AllocHGlobal(headerSize);Marshal.StructureToPtr(h,p,false);headers.Add(p);
                    Result(waveInPrepareHeader(handle,p,headerSize));Result(waveInAddBuffer(handle,p,headerSize));
                }
                lastDrain=SpeakerBinding.Clock;
                Result(waveInStart(handle));
            }catch{Dispose();throw;}
        }
        public void Pump(bool accept,Action<short[]> complete,double simulationTime=double.NaN)
        {
            Activity=false;DisplayRms=-1;
            if(!accept)Discard();
            if(!Active)return;
            // Drain a snapshot of queued buffers in capture order. Subtract
            // later audio already waiting when this UI update began.
            long tick=Presence.TransportNow;
            long stamp=System.Diagnostics.Stopwatch.GetTimestamp(),rate=System.Diagnostics.Stopwatch.Frequency;
            double delivered=stamp/(double)rate;
            int ready=0,remaining=0;
            for(;ready<headers.Count;ready++){
                var queued=(Header)Marshal.PtrToStructure(headers[(next+ready)%headers.Count],typeof(Header));
                if((queued.Flags&1)==0)break;
                remaining+=(int)Math.Min(Samples,queued.Recorded/2);
            }
            bool timely=BeginDrain(delivered,ready,headers.Count);
            int skip=UnusablePrefix(accept,ready,headers.Count,ready>0&&!timely);
            for(int i=0;i<ready;i++){
                var p=headers[next];var h=(Header)Marshal.PtrToStructure(p,typeof(Header));
                if((h.Flags&1)==0)break;
                int n=(int)Math.Min(Samples,h.Recorded/2);
                if(i>=skip&&n>0)Marshal.Copy(h.Data,data,0,n);
                remaining-=n;BeginTimedBlock(stamp,rate,simulationTime,remaining);
                Result(waveInAddBuffer(handle,p,headerSize));next=(next+1)%headers.Count;
                NoteBuffer(n,DateTime.UtcNow,tick,delivered,timely);
                if(i<skip||n<=0)continue;
                Segment(data,n,complete);
            }
        }
        internal void Segment(short[] buffer,int n,Action<short[]> complete)
        {
            // Device callbacks can contain less than one analysis window.
            // Keep both the noise estimate and the silence clock on the
            // original 40 ms grid, independent of packet boundaries.
            if(pending==0&&n==Samples){Analyze(buffer,n,0,complete);return;}
            int at=0;
            while(at<n){
                int count=Math.Min(Samples-pending,n-at);
                Array.Copy(buffer,at,window,pending,count);at+=count;pending+=count;
                if(pending<Samples)break;
                pending=0;
                Analyze(window,Samples,n-at,complete);
            }
        }
        void Analyze(short[] buffer,int n,int remaining,Action<short[]> complete)
        {
            long total=0,squares=0;
            for(int k=0;k<n;k++){int sample=buffer[k];total+=sample;squares+=(long)sample*sample;}
            double mean=total/(double)n;
            double sum=(n*squares-total*total)/(double)n;
            double rms=Math.Sqrt(sum/n);
            DisplayRms=Math.Max(DisplayRms,rms);
            double threshold=Math.Max(160,Math.Min(800,2.7*floor));
            bool voiced=rms>threshold;
            lastWindowEnd=WindowEnd(remaining);
            lastWindowVoiced=voiced;
            Activity|=voiced;
            if(!voiced&&phrase.Count==0){
                // A partly voiced onset can be quiet on average. Don't raise
                // the noise floor from that onset and mask the whole syllable.
                double half=0;
                if(rms>floor&&n>1)for(int k=0;k<n/2;k++){double sample=buffer[k]-mean;half+=sample*sample;}
                if(rms<=floor||n<2||Math.Max(half/(n/2),(sum-half)/(n-n/2))<=threshold*threshold)
                    floor+=.035*(Math.Min(360,rms)-floor);
                for(int k=0;k<n;k++){if(lead.Count==3*Samples)lead.Dequeue();lead.Enqueue(buffer[k]);}
                return;
            }
            if(phrase.Count==0){phrase.AddRange(lead);lead.Clear();}
            for(int k=0;k<n;k++)phrase.Add(buffer[k]);
            int previous=silence;
            silence=voiced?0:silence+n;
            // A gap may span seven full windows and two partial ones.
            // Test before throwing away the quiet run on a returning voice.
            if(previous>=7*Samples&&CloseQuietRun(n,previous,threshold,remaining,complete))return;
            if(phrase.Count<PhraseLimit)return;
            int active=phrase.Count-silence;
            // Do not orphan a final syllable shorter than one template.
            // Keep the original trough until the continuation fits. A quiet
            // run can still close the whole sound or precede another syllable.
            if(pendingSplit==0)pendingSplit=QuietestCut(phrase.Count-Acoustics.Hop/2);
            if(active-pendingSplit<Acoustics.MinimumSamples){
                if(silence==0||active<=MaximumClip)return;
                pendingSplit=QuietestCut(active-Acoustics.MinimumSamples);
            }
            EmitPrefix(pendingSplit,remaining,complete);
        }
        int QuietestCut(int latest){
            // Compare energy about each window's mean. A microphone's DC
            // offset must not turn a loud trough into a quiet boundary.
            // If a late trough needs a replacement, move the start of the
            // search by the extra blocks already buffered. This keeps the
            // look-back for matching faces and sounds within the usual span.
            int split=Acoustics.Rate*5+(phrase.Count-PhraseLimit)/Samples*Samples;
            long lowestEnergy=long.MaxValue;
            for(int i=split;i+Acoustics.Hop/2<=latest;i+=Acoustics.Hop){
                long sumSamples=0,sumSquares=0;
                for(int j=0;j<Acoustics.Hop;j++){
                    int sample=phrase[i+j];
                    sumSamples+=sample;
                    sumSquares+=(long)sample*sample;
                }
                long energy=Acoustics.Hop*sumSquares-sumSamples*sumSamples;
                if(energy<lowestEnergy){lowestEnergy=energy;split=i+Acoustics.Hop/2;}
            }
            return split;
        }
        void EmitPrefix(int split,int remaining,Action<short[]> complete){
            TailSeconds=(phrase.Count-split+remaining)/(double)Acoustics.Rate;
            complete(phrase.GetRange(0,split).ToArray());phrase.RemoveRange(0,split);
            pendingSplit=0;
        }
        // Locate the change in energy on either side of a run already
        // confirmed by whole windows. Clipping limits the influence of a
        // brief impulse. No future frame or second recording is needed.
        int EnergyEdge(int from,int to,double gain,double baseline,bool falling)
        {
            int edge=from;double score=0,best=0;
            for(int i=from;i<to;i++){
                double sample=phrase[i]-baseline;
                score+=Math.Min(16,sample*sample*gain)-1;
                if(falling?score>best:score<best){best=score;edge=i+1;}
            }
            return edge;
        }
        bool CloseQuietRun(int n,int previous,double threshold,int remaining,Action<short[]> complete)
        {
            int onset=phrase.Count-n-previous;
            // The interior is free of the two boundary windows. Use its
            // measured noise to distinguish a soft edge from a quiet room.
            long total=0,squares=0;
            for(int i=onset+Samples;i<onset+6*Samples;i++){
                int sample=phrase[i];total+=sample;squares+=(long)sample*sample;
            }
            const int count=5*Samples;
            double baseline=total/(double)count;
            double noise=Math.Sqrt(count*squares-total*total)/count;
            double local=Math.Min(threshold,Math.Max(floor,2.7*noise));
            double gain=2/(local*local+threshold*threshold);
            int start=EnergyEdge(Math.Max(0,onset-Samples),onset+Samples,gain,baseline,true);
            int end=EnergyEdge(phrase.Count-n-Samples,phrase.Count,gain,baseline,false);
            if(end-start<8*Samples)return false;
            // A soft edge inside the first quiet window can extend beyond
            // the maximum clip. Split before it without repeating samples.
            if(start>MaximumClip){
                int split=QuietestCut(start-Acoustics.MinimumSamples);
                EmitPrefix(split,remaining,complete);start-=split;
            }
            int useful=Math.Min(start+Samples,MaximumClip);
            TailSeconds=(phrase.Count-useful+remaining)/(double)Acoustics.Rate;
            if(useful>=Acoustics.MinimumSamples)complete(phrase.GetRange(0,useful).ToArray());
            // A returning syllable can share the very window that completed
            // the gap. Preserve the suffix, with its original sample order.
            int resume=start+8*Samples;
            // Keep the mixed window as pre-roll, including a possible weak
            // onset at its very last sample. Never repeat the first clip.
            if(resume<phrase.Count)resume=Math.Min(resume,phrase.Count-n);
            int earliest=Math.Max(useful,phrase.Count-3*Samples);
            resume=Math.Max(resume,earliest);
            while(resume>earliest&&Math.Abs(phrase[resume-1]-baseline)>local)resume--;
            for(int i=resume;i<phrase.Count;i++)lead.Enqueue(phrase[i]);
            phrase.Clear();silence=pendingSplit=0;
            return true;
        }
        public void Finish(Action<short[]> complete)
        {
            try{
                if(pending>0)Analyze(window,pending,0,complete);
                // A short final block may leave the original trough too
                // late for two complete clips and the stream too long for one.
                if(phrase.Count>MaximumClip){
                    int active=phrase.Count-silence;
                    if(active<=MaximumClip){
                        EmitPrefix(Math.Min(active+Samples,MaximumClip),0,complete);
                        return;
                    }
                    EmitPrefix(QuietestCut(phrase.Count-Acoustics.MinimumSamples),0,complete);
                }
                TailSeconds=0;
                if(phrase.Count>=Acoustics.MinimumSamples)complete(phrase.ToArray());
            }finally{Discard();}
        }
        void Discard()
        {
            phrase.Clear();lead.Clear();pending=silence=pendingSplit=0;TailSeconds=0;lastWindowEnd=double.NaN;
            Array.Clear(window,0,window.Length);Array.Clear(data,0,data.Length);
        }
        public void Dispose()
        {
            if(Active){
                waveInReset(handle);
                foreach(var p in headers){
                    waveInUnprepareHeader(handle,p,headerSize);
                    var h=(Header)Marshal.PtrToStructure(p,typeof(Header));Marshal.FreeHGlobal(h.Data);Marshal.FreeHGlobal(p);
                }
                waveInClose(handle);handle=IntPtr.Zero;
            }
            LastBuffer=DateTime.MinValue;LastReceipt=0;LastTimedAt=double.NegativeInfinity;lastDrain=double.NaN;Activity=false;DisplayRms=-1;next=0;headers.Clear();Discard();floor=85;
            listening=false;buffersBeforeListening=0;
        }
    }
}
