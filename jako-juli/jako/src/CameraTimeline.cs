using System;

namespace Tunek
{
    // One reader, one timeline. Only timestamps and counters survive a read.
    // A delivered buffer confirms transport, not a new independent observation.
    internal enum CameraSample { Duplicate, Fresh, NewSeries }
    // Take the delivery and its diagnostic category under the same lock.
    // The category can only describe a timeout already determined by age.
    internal struct CameraDelivery
    {
        internal readonly long Tick;
        readonly StreamIssue detail;
        internal CameraDelivery(long tick,StreamIssue detail){Tick=tick;this.detail=detail;}
        internal StreamIssue Describe(StreamIssue issue){
            return (issue&StreamIssue.CameraStale)==0?issue:issue|detail;
        }
    }
    // A new segment is required even if an intervening ambiguous view
    // arrives and disappears between two updates of the body model.
    internal struct FaceObservation
    {
        internal readonly double At;
        internal readonly int Count;
        internal readonly long Segment;
        internal readonly double HeightToWidth;
        internal readonly int GridWidth;
        internal FaceObservation(double at,int count,long segment=0,double heightToWidth=1,int gridWidth=0){
            At=at;Count=count;Segment=segment;HeightToWidth=heightToWidth;GridWidth=gridWidth;
        }
    }
    internal sealed class CameraTimeline
    {
        // The camera worker and UI share only the transport stamps. Order
        // them by elapsed time, even if Windows adjusts UTC between frames.
        readonly object transport=new object();
        long lastAttempt,lastReceipt,lastNotice,lastEmpty;
        bool processing;
        DateTime lastDelivery;
        internal DateTime LastDelivery {get{lock(transport)return lastDelivery;}}
        internal long LastReceipt {get{lock(transport)return lastReceipt;}}
        internal void Notified(long tick){lock(transport)lastNotice=Math.Max(lastNotice,tick);}
        internal void Empty(long tick){lock(transport)lastEmpty=Math.Max(lastEmpty,tick);}
        internal CameraDelivery Delivery {
            get{
                lock(transport)return new CameraDelivery(lastReceipt,
                    lastNotice<=lastReceipt?StreamIssue.NoLaterCameraCallback:
                    lastNotice==lastEmpty?StreamIssue.CameraBufferEmpty:StreamIssue.CameraBufferPending);
            }
        }
        internal const int SampleIntervalMs=220;
        bool SelectSample(long tick){
            if(tick<=0||lastAttempt!=0&&tick-lastAttempt<SampleIntervalMs*TimeSpan.TicksPerMillisecond)return false;
            lastAttempt=tick;
            return true;
        }
        internal bool TrySample(long tick){lock(transport)return SelectSample(tick);}
        bool Confirm(DateTime at,long tick){
            if(tick<=lastReceipt)return false;
            lastReceipt=tick;lastDelivery=at;return true;
        }
        internal void Received(DateTime at,long tick){lock(transport)Confirm(at,tick);}
        // Called only for an acquired pixel buffer, never a notification.
        // A receipt while busy still proves transport. It cannot consume the
        // next observation slot or make the previous picture new again.
        internal bool BeginFrame(DateTime at,long tick){
            lock(transport){
                if(!Confirm(at,tick)||processing||!SelectSample(tick))return false;
                processing=true;
                return true;
            }
        }
        internal void EndFrame(){lock(transport)processing=false;}

        internal const double SightTimeout=1.3;
        // Compare the inclusive end only. Callers still enforce strict
        // acquisition order before using a frame as new evidence.
        internal static bool WithinSight(double at,double since){
            return WithinGap(at,since,SightTimeout);
        }
        internal static bool Current(double sampledAt,double now){
            return now>=sampledAt&&WithinSight(now,sampledAt);
        }
        internal static bool WithinGap(double at,double since,double gap){
            // Do not add a rounded absolute deadline and a second full
            // tolerance. At long uptimes that can admit a late microsecond.
            return at-since<=gap+VisualClock.CaptureSlackLimit&&VisualClock.By(at,since+gap);
        }
        // Do not recycle an earlier stamp within the longest pending
        // audiovisual comparison, even if a short sequence loops in order.
        const double ReplaySpan=8;
        double delivered=double.NegativeInfinity,accepted,stampAt,alternateAt,alternateStart;
        TimeSpan? stamp,resumeCandidate;
        double resumeAt;
        TimeSpan alternate,alternateFirst;
        int streak,missing;
        bool fallback;

        // An increasing hardware stamp can still belong to old video.
        // Compare elapsed time on the two clocks, not their absolute origins.
        // Bound the history by the sampling cadence and store no pixels.
        struct FrameClock {
            internal double At;
            internal TimeSpan Tag;
        }
        readonly FrameClock[] history=new FrameClock[1+(int)(ReplaySpan*1000/SampleIntervalMs)];
        // Over longer runs allow one sampling interval of drift per
        // comparison window. Keep the point from which the source has
        // fallen furthest behind even at that conservative clock rate.
        const double MinimumPace=1-SampleIntervalMs*.001/ReplaySpan;
        FrameClock pace;
        int head,count;
        static bool InStep(double at,double start,double elapsed,double limit){
            return Math.Abs((at-start)-elapsed)<=limit+VisualClock.RoundingAllowance(at);
        }
        bool Drifted(double at,TimeSpan next){
            double elapsed=(next-stamp.Value).TotalSeconds;
            if(elapsed-(at-stampAt)>SightTimeout+VisualClock.RoundingAllowance(at))return true;
            if(fallback)return false;
            double limit=(next-pace.Tag).TotalSeconds+SightTimeout;
            // Do not spend the long-run tolerance inside the first window.
            if(limit>ReplaySpan)limit=ReplaySpan+(limit-ReplaySpan)/MinimumPace;
            if(!WithinGap(at,pace.At,limit))return true;
            if(!WithinGap(at,stampAt,elapsed+SightTimeout))return true;
            // Many short delays can exceed the sight lifetime together.
            // Age the references only as accepted frames advance. Waiting on
            // rejected buffers alone cannot make a late stream current.
            for(int i=0;i<count;i++){
                var mark=history[i];
                if(WithinGap(stampAt,mark.At,ReplaySpan)&&
                    !WithinGap(at,mark.At,(next-mark.Tag).TotalSeconds+SightTimeout))return true;
            }
            return false;
        }
        void Remember(double at,TimeSpan next,bool restart){
            if(restart)head=count=0;
            if(count==0||(next-pace.Tag).TotalSeconds>=(at-pace.At)*MinimumPace)
                pace=new FrameClock{At=at,Tag=next};
            if(count>0){
                double last=history[(head+history.Length-1)%history.Length].At;
                if(!VisualClock.By(last+SampleIntervalMs*.001,at))return;
            }
            history[head]=new FrameClock{At=at,Tag=next};
            head=(head+1)%history.Length;
            count=Math.Min(history.Length,count+1);
        }

        // UTC timestamps label the visual field. The elapsed clock aligns
        // face and mouth samples with audio. Move both back by the same
        // observed delay, leaving transport and sampling at delivery time.
        double lastCapture=double.NegativeInfinity;
        internal CameraSample ReadFrame(ref DateTime utc,ref double at,TimeSpan? hardware){
            var previous=stamp;
            double priorDelivery=stampAt;
            var result=Read(at,hardware);
            if(result==CameraSample.Duplicate)return result;
            if(hardware.HasValue){
                // A previous delivery bounds how late this frame could have
                // been captured for the measured device interval. Require two
                // such bounds so one anomalous tag cannot shift a whole clip.
                double first=at,second=at;
                for(int i=0;i<count;i++){
                    var mark=history[i];
                    if(mark.Tag>=hardware.Value||!WithinGap(at,mark.At,ReplaySpan))continue;
                    double bound=mark.At+(hardware.Value-mark.Tag).TotalSeconds;
                    if(bound<first){second=first;first=bound;}
                    else if(bound<second)second=bound;
                }
                // When a low-latency reference leaves the time window,
                // release its correction at the allowed rate of clock drift.
                // A new series never inherits this rate limit.
                if(result==CameraSample.Fresh&&previous.HasValue&&lastCapture>double.NegativeInfinity&&
                    !VisualClock.By(priorDelivery,lastCapture))
                    second=Math.Min(second,lastCapture+(hardware.Value-previous.Value).TotalSeconds/MinimumPace);
                if(second<=lastCapture)return CameraSample.Duplicate;
                long ticks=(long)Math.Round((at-second)*TimeSpan.TicksPerSecond);
                utc=utc.AddTicks(-ticks);
                at=second;
            }
            if(lastCapture>double.NegativeInfinity&&!WithinSight(at,lastCapture))result=CameraSample.NewSeries;
            lastCapture=at;
            return result;
        }

        internal CameraSample Read(double at,TimeSpan? hardware){
            if(!(at>delivered)||double.IsInfinity(at))return CameraSample.Duplicate;
            delivered=at;
            // Hardware may keep returning a frozen image or no new image
            // while busy. Only accepted observations can bridge the gap.
            bool gap=(stamp.HasValue||fallback)&&!WithinSight(at,accepted);
            if(!hardware.HasValue){
                streak=0;resumeCandidate=null;
                // Devices that never supply a timestamp use acquisition time.
                // A single missing tag must not bypass a repeated hardware tag.
                if(stamp.HasValue&&!fallback){
                    missing=Math.Min(3,missing+1);
                    if(missing<3||WithinSight(at,accepted))return CameraSample.Duplicate;
                    fallback=true;accepted=at;return CameraSample.NewSeries;
                }
                fallback=true;accepted=at;return gap?CameraSample.NewSeries:CameraSample.Fresh;
            }
            missing=0;
            var next=hardware.Value;
            if(next<TimeSpan.Zero||next==stamp){streak=0;resumeCandidate=null;return CameraSample.Duplicate;}
            if(stamp.HasValue&&next<stamp.Value&&(stamp.Value-next).TotalSeconds<=ReplaySpan){
                streak=0;resumeCandidate=null;return CameraSample.Duplicate;
            }
            bool reset=false;
            if(stamp.HasValue&&(next<stamp.Value||Drifted(at,next))){
                // A single outlier must not move the watermark. A clock reset
                // needs sustained progress on both clocks after sight expired.
                resumeCandidate=null;
                if(streak>0&&next<=alternate){
                    if(next<alternate)streak=0;
                    return CameraSample.Duplicate;
                }
                if(streak==0||!WithinSight(at,alternateAt)||
                    !InStep(at,alternateStart,(next-alternateFirst).TotalSeconds,.65)){
                    streak=1;alternateStart=at;alternateFirst=next;
                }else streak++;
                alternate=next;alternateAt=at;
                // A slow feed must not repeatedly qualify as a new clock.
                double progress=(next-alternateFirst).TotalSeconds;
                if(streak<3||WithinSight(at,alternateStart)||WithinSight(at,accepted))return CameraSample.Duplicate;
                if(progress<=SightTimeout||!WithinGap(at,alternateStart,progress/MinimumPace)){
                    streak=0;
                    return CameraSample.Duplicate;
                }
                reset=true;
            }else if(fallback){
                // A lone tag after untagged buffers may itself be stale. Keep
                // acquisition-time observations usable until the device clock
                // advances across two readings, then discard cross-clock pairs.
                if(resumeCandidate.HasValue&&next==resumeCandidate.Value)return CameraSample.Duplicate;
                if(!resumeCandidate.HasValue||next<resumeCandidate.Value||!WithinSight(at,resumeAt)||
                    !InStep(at,resumeAt,(next-resumeCandidate.Value).TotalSeconds,SightTimeout)){
                    resumeCandidate=next;resumeAt=at;return CameraSample.Duplicate;
                }
                reset=true;
            }
            // A gap separates observations but does not reset a continuing
            // device clock. Otherwise sparse arrivals shed accumulated lag.
            Remember(at,next,reset);
            stamp=next;stampAt=accepted=at;streak=0;resumeCandidate=null;fallback=false;
            return reset||gap?CameraSample.NewSeries:CameraSample.Fresh;
        }
    }
}
