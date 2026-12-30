using System;

namespace Tunek
{
    // One foot, one observation stream. Only the rising relay bits enter.
    // These predictions never drive a pose, attention or motor command.
    internal sealed class ToeSequence
    {
        internal const int QuietMs=250,HorizonMs=125;
        // Age evidence by one matching completed event, never by frame.
        static readonly double Retain=Math.Pow(.5,1.0/4);
        struct Evidence
        {
            internal long Trials,Hits;
            internal double Weight,Positive;
            internal double Probability {get{return (1.0+Hits)/(2.0+Trials);}}
            internal double Recent {get{return (1+Positive)/(2+Weight);}}
            // One bin per first relay spike delay. No spike is a valid
            // observation in the denominator, with no mass in these bins.
            long[] first;
            double[] weighted;
            internal long CountAt(int ms){return first==null?0:first[ms-1];}
            internal double WeightAt(int ms){return weighted==null?0:weighted[ms-1];}
            internal void Add(int delay,bool trackRecent){
                bool hit=delay>0;
                if(hit&&first==null){
                    first=new long[HorizonMs];
                    if(trackRecent)weighted=new double[HorizonMs];
                }
                if(weighted!=null){
                    for(int t=0;t<HorizonMs;t++)weighted[t]*=Retain;
                    if(hit)weighted[delay-1]++;
                }
                if(hit)first[delay-1]++;
                Trials++;
                if(hit)Hits++;
                Weight=Weight*Retain+1;
                Positive=Positive*Retain+(hit?1:0);
            }
        }
        internal struct Loss
        {
            internal double Pooled,ByLead,Recent;
            internal void Include(Loss value,long count){
                Pooled+=(value.Pooled-Pooled)/count;
                ByLead+=(value.ByLead-ByLead)/count;
                Recent+=(value.Recent-Recent)/count;
            }
        }
        // A second comparison for both feet together. Predict new sensory
        // emissions only. Previously emitted spikes arriving after the
        // opening are real costs, but cannot count as new observations.
        internal sealed class ChangeForecast {
            internal struct Pair {
                internal double Left,Right;
                internal double Error(Pair actual){
                    return .5*(Math.Abs(Left-actual.Left)+Math.Abs(Right-actual.Right));
                }
            }
            struct Record {
                internal long Count;
                internal Pair Mean;
                internal void Add(Pair p){
                    Count++;
                    Mean.Left+=(p.Left-Mean.Left)/Count;
                    Mean.Right+=(p.Right-Mean.Right)/Count;
                }
            }
            // Within one signed pattern, regress each foot's new spike
            // count on its own earlier tonic count. Center online. With
            // no variation this is exactly the signed mean. A penalty
            // of one squared spike regularizes small differences.
            struct Trend {
                double center,variance,covariance,withOther,otherResponse;
                internal double At(double x,double mean){
                    return Math.Max(0,mean+(x-center)*covariance/(1+variance));
                }
                // Compare at the same regularization on the local signal.
                // First remove the linear part of the opposite count that
                // the local count already explains. A duplicate predictor
                // must never change the effective penalty on the first one.
                internal double Paired(double x,double z,double mean,Trend opposite){
                    double slope=variance>1e-12?withOther/variance:0;
                    double spread=opposite.variance-slope*withOther;
                    if(spread<=1e-12*Math.Max(1,opposite.variance))return At(x,mean);
                    double residual=(z-opposite.center)-slope*(x-center);
                    double extra=(otherResponse-slope*covariance)/(1+spread);
                    return Math.Max(0,mean+(x-center)*covariance/(1+variance)+extra*residual);
                }
                internal void Add(double x,double z,double oldOtherCenter,double y,double updatedMean,long n){
                    double dx=x-center,dz=z-oldOtherCenter;
                    center+=dx/n;
                    variance+=dx*(x-center);
                    covariance+=dx*(y-updatedMean);
                    withOther+=dz*(x-center);
                    otherResponse+=dz*(y-updatedMean);
                }
                // Keep centered sums at their actual decayed mass. Computing
                // both deltas before moving the means avoids subtracting two
                // large raw moments when the tonic input barely varies.
                internal void Reweight(double dx,double dz,double dy,double mass){
                    double share=(mass-1)/mass;
                    center+=dx/mass;
                    variance=Retain*variance+share*dx*dx;
                    covariance=Retain*covariance+share*dx*dy;
                    withOther=Retain*withOther+share*dx*dz;
                    otherResponse=Retain*otherResponse+share*dz*dy;
                }
                internal static void Recent(ref Trend a,ref Trend b,Pair prior,Pair result,ref Pair mean,ref double mass){
                    mass=Retain*mass+1;
                    double dx=prior.Left-a.center,dz=prior.Right-b.center;
                    double dy=result.Left-mean.Left,dw=result.Right-mean.Right;
                    a.Reweight(dx,dz,dy,mass);b.Reweight(dz,dx,dw,mass);
                    mean.Left+=dy/mass;mean.Right+=dw/mass;
                }
                internal static void Learn(ref Trend a,ref Trend b,Pair prior,Pair result,Pair mean,long n){
                    // Both deltas use the same pre-update pair of centers.
                    double left=a.center,right=b.center;
                    a.Add(prior.Left,prior.Right,right,result.Left,mean.Left,n);
                    b.Add(prior.Right,prior.Left,left,result.Right,mean.Right,n);
                }
            }
            // One clock per pattern. Other patterns, packet repeats and
            // interrupted windows never age the matching observations.
            struct Trace {
                internal Trend Left,Right;
                internal Pair Mean;
                internal double Mass;
                internal Pair Predict(Pair prior){
                    return new Pair{Left=Left.Paired(prior.Left,prior.Right,Mean.Left,Right),
                        Right=Right.Paired(prior.Right,prior.Left,Mean.Right,Left)};
                }
                internal void Learn(Pair prior,Pair result){
                    Trend.Recent(ref Left,ref Right,prior,result,ref Mean,ref Mass);
                }
            }
            // Fit a single weight for the two feet together. Each complete
            // outcome contributes its error against the two predictions
            // that were actually available at onset. With identical
            // predictions neither sufficient statistic changes.
            struct Comparison {
                double cross,norm;
                internal double Weight {
                    get{return Math.Max(0,Math.Min(1,(.5+cross)/(1+norm)));}
                }
                internal void Learn(Pair all,Pair recent,Pair actual){
                    double x=recent.Left-all.Left,y=recent.Right-all.Right;
                    cross+=x*(actual.Left-all.Left)+y*(actual.Right-all.Right);
                    norm+=x*x+y*y;
                }
            }
            readonly Comparison[] comparisons=new Comparison[16];
            readonly Trace[] traces=new Trace[16];
            readonly Trend[] trends=new Trend[32];
            internal struct Estimate {
                internal int Mask;
                internal Pair Active,Rising,Signed,Prior,Adjusted,Paired,Recent;
                internal double RecentWeight;
                internal Pair Combined {
                    get{
                        return new Pair{Left=Paired.Left+RecentWeight*(Recent.Left-Paired.Left),
                            Right=Paired.Right+RecentWeight*(Recent.Right-Paired.Right)};
                    }
                }
                internal bool Known;
            }
            // Bits 0 and 1 mark the feet with a rising relay. Bits 2
            // and 3 do the same for falling. No digit or phase ordering.
            readonly Record[] signed=new Record[16],active=new Record[4],rising=new Record[4];
            int quiet,opening,remaining;
            Pair result;
            internal Estimate? Pending {get;private set;}
            internal Estimate? Last {get;private set;}
            internal Pair Observed {get;private set;}
            internal long Completed {get;private set;}
            internal long Scored {get;private set;}
            internal double ActiveError {get;private set;}
            internal double RisingError {get;private set;}
            internal double SignedError {get;private set;}
            internal double AdjustedError {get;private set;}
            internal double PairedError {get;private set;}
            internal double RecentError {get;private set;}
            internal double CombinedError {get;private set;}
            internal void Interrupt(){
                quiet=opening=remaining=0;Pending=Last=null;
                Observed=result=default(Pair);
            }
            static int Feet(int mask){return (mask|(mask>>2))&3;}
            internal void Tick(int mask,bool closed,int left,int right,Pair prior=default(Pair)){
                bool ready=quiet==QuietMs;
                quiet=mask==0?Math.Min(QuietMs,quiet+1):0;
                if(remaining>0){
                    result.Left+=left;result.Right+=right;
                    if(--remaining==0)Complete();
                    return;
                }
                if(opening==0&&!ready)return;
                opening|=mask;
                if(opening==0||!closed)return;
                // Include every signed relay in the first pressure sample.
                // The outcome starts on the next millisecond, even when
                // two feet responded in the opening sample.
                var a=trends[2*opening];var b=trends[2*opening+1];var mean=signed[opening].Mean;
                var adjusted=new Pair{Left=a.At(prior.Left,mean.Left),Right=b.At(prior.Right,mean.Right)};
                var paired=new Pair{Left=a.Paired(prior.Left,prior.Right,mean.Left,b),
                    Right=b.Paired(prior.Right,prior.Left,mean.Right,a)};
                Pending=new Estimate{Mask=opening,Known=signed[opening].Count>0,Prior=prior,Adjusted=adjusted,Paired=paired,
                    Active=active[Feet(opening)].Mean,Rising=rising[opening&3].Mean,
                    RecentWeight=comparisons[opening].Weight,
                    Signed=signed[opening].Mean,Recent=traces[opening].Predict(prior)};
                opening=0;remaining=HorizonMs;result=default(Pair);
            }
            void Complete(){
                var p=Pending.Value;
                if(p.Known){
                    Scored++;
                    ActiveError+=(p.Active.Error(result)-ActiveError)/Scored;
                    RisingError+=(p.Rising.Error(result)-RisingError)/Scored;
                    SignedError+=(p.Signed.Error(result)-SignedError)/Scored;
                    AdjustedError+=(p.Adjusted.Error(result)-AdjustedError)/Scored;
                    PairedError+=(p.Paired.Error(result)-PairedError)/Scored;
                    RecentError+=(p.Recent.Error(result)-RecentError)/Scored;
                    CombinedError+=(p.Combined.Error(result)-CombinedError)/Scored;
                    comparisons[p.Mask].Learn(p.Paired,p.Recent,result);
                }
                active[Feet(p.Mask)].Add(result);
                rising[p.Mask&3].Add(result);
                signed[p.Mask].Add(result);
                traces[p.Mask].Learn(p.Prior,result);
                var group=signed[p.Mask];
                Trend.Learn(ref trends[2*p.Mask],ref trends[2*p.Mask+1],p.Prior,result,group.Mean,group.Count);
                Last=p;Observed=result;Completed++;Pending=null;
            }
        }
        // One independent prediction per unilateral onset, across the two
        // rising relay streams. The other foot has no leader in the opening
        // pressure sample. A gap cancels the observation, even after a hit.
        internal sealed class AcrossFeet
        {
            // Index 0 on each side pools all opening masks on that side.
            readonly Evidence[] records=new Evidence[32];
            // A digit may rise on its own or with any of its neighbours.
            // Use one Bernoulli outcome per digit per completed window.
            sealed class DigitMemory {
                readonly long[] trials=new long[32],hits=new long[32*4];
                readonly double[] weight=new double[32],recent=new double[32*4];
                Loss mean;
                internal long Scored {get;private set;}
                internal Loss? Mean {get{return Scored==0?(Loss?)null:mean;}}
                internal bool Seen(int group){return trials[group]!=0;}
                internal long Responses(int group){return trials[group];}
                internal long Participants(int group,int digit){return hits[group*4+digit];}
                internal double Probability(int group,int digit){
                    return (1.0+hits[group*4+digit])/(2.0+trials[group]);
                }
                // Refuse to break a tie by digit number. The leader must
                // have participated in a majority of previous first samples.
                internal int Leader(int group){
                    int best=-1;
                    long high=trials[group]/2;
                    for(int d=0;d<4;d++){
                        long count=hits[group*4+d];
                        if(count>high){high=count;best=d;}
                        else if(count==high)best=-1;
                    }
                    return best;
                }
                internal Loss? Record(int side,int group,int bits){
                    bool score=trials[group]>0;
                    var loss=new Loss();
                    for(int d=0;d<4;d++){
                        int global=side*4+d,local=group*4+d;
                        int y=(bits>>d)&1;
                        if(score){
                            loss.Pooled+=Square((1.0+hits[global])/(2.0+trials[side])-y);
                            loss.ByLead+=Square((1.0+hits[local])/(2.0+trials[group])-y);
                            loss.Recent+=Square((1+recent[local])/(2+weight[group])-y);
                        }
                        hits[global]+=y;hits[local]+=y;
                        recent[local]=recent[local]*Retain+y;
                    }
                    trials[side]++;trials[group]++;
                    weight[group]=weight[group]*Retain+1;
                    if(!score)return null;
                    loss.Pooled*=.25;loss.ByLead*=.25;loss.Recent*=.25;
                    mean.Include(loss,++Scored);
                    return loss;
                }
            }
            readonly DigitMemory allDigits=new DigitMemory(),firstGroup=new DigitMemory();
            int quiet,opening,remaining,side,group,first,followers,firstBits;
            bool groupClosed;
            internal int LastDigits {get;private set;}
            internal Loss? LastDigitLoss {get;private set;}
            internal Loss? MeanDigitLoss {get{return allDigits.Mean;}}
            internal int? FirstDigits {get;private set;}
            internal Loss? LastFirstLoss {get;private set;}
            internal Loss? MeanFirstLoss {get{return firstGroup.Mean;}}
            internal long FirstScored {get{return firstGroup.Scored;}}
            readonly DigitMemory[] byTonic=new DigitMemory[4];
            // Separate "any response" from "which digits, given a response".
            // Pool exactly the same known loads for the two forecasts. A
            // completed silent interval counts only in the first denominator.
            readonly long[] windows=new long[4*32];
            // One incidence history per starting side and prior load, shared
            // across opening masks. No digit identity crosses this boundary.
            struct LoadHistory {
                long n,hits;
                double weight,positive,pastError,shortError;
                internal void Forecast(int y,ref ResponseError e){
                    double all=(1.0+hits)/(2.0+n),recent=(1+positive)/(2+weight);
                    double a=Math.Exp(-2*pastError),b=Math.Exp(-2*shortError);
                    e.LongProbability=all;e.ShortProbability=recent;e.ShortWeight=b/(a+b);
                    e.MixedProbability=(a*all+b*recent)/(a+b);
                    e.LongLoss=Square(all-y);e.ShortLoss=Square(recent-y);
                    e.MixedLoss=Square(e.MixedProbability-y);
                    // The weights above use only previous errors for this load.
                    pastError=Retain*pastError+e.LongLoss;
                    shortError=Retain*shortError+e.ShortLoss;
                    n++;hits+=y;weight=Retain*weight+1;positive=Retain*positive+y;
                }
            }
            readonly LoadHistory[] byLoad=new LoadHistory[8];
            // Reliability is learned separately for each starting side. All
            // four component probabilities are frozen before the observation.
            // Fixed share keeps a history available even after a long run
            // of evidence against it. The rate is a modelling choice.
            sealed class CueReliability {
                const double Share=1.0/64;
                double mask=.25,both=.25,load=.25,recent=.25;
                internal void Forecast(double byMask,double byBoth,int hit,ref ResponseError e){
                    e.MaskWeight=mask;e.BothWeight=both;e.LoadWeight=load;e.RecentWeight=recent;
                    e.CueProbability=mask*byMask+both*byBoth+load*e.LongProbability+recent*e.ShortProbability;
                    e.CueLoss=Square(e.CueProbability-hit);
                    double a=mask*(hit==1?byMask:1-byMask);
                    double b=both*(hit==1?byBoth:1-byBoth);
                    double c=load*(hit==1?e.LongProbability:1-e.LongProbability);
                    double d=recent*(hit==1?e.ShortProbability:1-e.ShortProbability);
                    double total=a+b+c+d;
                    if(!(total>0))return;
                    double scale=(1-Share)/total;
                    mask=Share/4+a*scale;both=Share/4+b*scale;
                    load=Share/4+c*scale;recent=Share/4+d*scale;
                }
            }
            readonly CueReliability[] cues={new CueReliability(),new CueReliability()};
            internal struct ResponseError {
                internal double MaskWeight,BothWeight,LoadWeight,RecentWeight;
                internal double CueProbability,CueLoss,CueJoint;
                internal double LongProbability,ShortProbability,ShortWeight,MixedProbability;
                internal double LongLoss,ShortLoss,MixedLoss,MixedJoint;
                internal double Any,LoadedAny,Joint,LoadedJoint,Conditional;
                internal void Include(ResponseError e,long n){
                    MaskWeight+=(e.MaskWeight-MaskWeight)/n;BothWeight+=(e.BothWeight-BothWeight)/n;
                    LoadWeight+=(e.LoadWeight-LoadWeight)/n;RecentWeight+=(e.RecentWeight-RecentWeight)/n;
                    CueProbability+=(e.CueProbability-CueProbability)/n;
                    CueLoss+=(e.CueLoss-CueLoss)/n;CueJoint+=(e.CueJoint-CueJoint)/n;
                    LongProbability+=(e.LongProbability-LongProbability)/n;
                    ShortProbability+=(e.ShortProbability-ShortProbability)/n;
                    ShortWeight+=(e.ShortWeight-ShortWeight)/n;
                    MixedProbability+=(e.MixedProbability-MixedProbability)/n;
                    LongLoss+=(e.LongLoss-LongLoss)/n;ShortLoss+=(e.ShortLoss-ShortLoss)/n;
                    MixedLoss+=(e.MixedLoss-MixedLoss)/n;MixedJoint+=(e.MixedJoint-MixedJoint)/n;
                    Any+=(e.Any-Any)/n;LoadedAny+=(e.LoadedAny-LoadedAny)/n;
                    Joint+=(e.Joint-Joint)/n;LoadedJoint+=(e.LoadedJoint-LoadedJoint)/n;
                    Conditional+=(e.Conditional-Conditional)/n;
                }
            }
            ResponseError response;
            internal long KnownWindows {get;private set;}
            internal long QuietWindows {get;private set;}
            internal ResponseError? LastResponse {get;private set;}
            internal ResponseError? MeanResponse {get{return KnownWindows==0?(ResponseError?)null:response;}}
            void ScoreResponse(bool sampleClosed){
                LastResponse=null;
                if(tonic<0||(!groupClosed&&(first!=0||!sampleClosed)))return;
                int index=32*tonic+group;
                var own=byTonic[tonic];
                long attempts=0,answers=0;
                for(int l=0;l<4;l++){
                    attempts+=windows[32*l+group];
                    if(byTonic[l]!=null)answers+=byTonic[l].Responses(group);
                }
                double any=(1.0+answers)/(2.0+attempts);
                double loaded=(1.0+(own==null?0:own.Responses(group)))/(2.0+windows[index]);
                int observed=first==0?0:1;
                var e=new ResponseError{Any=Square(any-observed),LoadedAny=Square(loaded-observed)};
                byLoad[4*(side/16)+tonic].Forecast(observed,ref e);
                cues[side/16].Forecast(any,loaded,observed,ref e);
                for(int d=0;d<4;d++){
                    long seen=0;
                    for(int l=0;l<4;l++)
                        if(byTonic[l]!=null)seen+=byTonic[l].Participants(group,d);
                    double p=(1.0+seen)/(2.0+answers);
                    double q=own==null ? .5 : own.Probability(group,d);
                    int y=(firstBits>>d)&1;
                    e.Joint+=.25*Square(any*p-y);
                    e.LoadedJoint+=.25*Square(loaded*q-y);
                    e.MixedJoint+=.25*Square(e.MixedProbability*q-y);
                    e.CueJoint+=.25*Square(e.CueProbability*q-y);
                    e.Conditional+=.25*Square(q-y);
                }
                // RecordContext subsequently adds the observed first group,
                // if any. Comparing before that write avoids self-prediction.
                windows[index]++;
                if(observed==0)QuietWindows++;
                LastResponse=e;response.Include(e,++KnownWindows);
            }
            // Use each new side, opening group and earlier load just once.
            // A mirror is a candidate comparison, not a prescribed mapping.
            // Learn a separate correspondence in each direction. These
            // eight rows do not update the ordinary first-response counts.
            readonly long[] examples=new long[8],correspondence=new long[8*4];
            internal struct TransferError {
                internal double Side,Mirror,Learned,Combined,Discounted;
                internal void Include(TransferError value,long n){
                    Discounted+=(value.Discounted-Discounted)/n;
                    Combined+=(value.Combined-Combined)/n;
                    Side+=(value.Side-Side)/n;
                    Mirror+=(value.Mirror-Mirror)/n;
                    Learned+=(value.Learned-Learned)/n;
                }
            }
            // One cumulative error per estimate and direction. There are
            // only 15 opening masks x 4 earlier loads per direction. Even
            // sixty errors of one leave exp(-120) safely above underflow.
            readonly TransferError[] errors=new TransferError[2];
            // Compare two histories of forecast reliability on exactly the
            // same examples. Decay only prior errors, never the underlying
            // observations or the correspondence learned from them.
            readonly TransferError[] recentErrors=new TransferError[2];
            static TransferError Weights(TransferError old){
                double a=Math.Exp(-2*old.Side),b=Math.Exp(-2*old.Mirror),c=Math.Exp(-2*old.Learned);
                double sum=a+b+c;
                return new TransferError{Side=a/sum,Mirror=b/sum,Learned=c/sum};
            }
            internal TransferError? LastRecentWeights {get;private set;}
            TransferError transfer;
            internal TransferError? LastWeights {get;private set;}
            internal long Transfers {get;private set;}
            internal TransferError? LastTransfer {get;private set;}
            internal TransferError? MeanTransfer {get{return Transfers==0?(TransferError?)null:transfer;}}
            void CompareSides(){
                if(!groupClosed||tonic<0)return;
                var own=byTonic[tonic];
                if(own!=null&&own.Seen(group))return;
                var other=byTonic[((tonic&1)<<1)|(tonic>>1)];
                if(other==null)return;
                int opposite=group^16;
                int leader=other.Leader(opposite);
                if(leader<0)return;
                int direction=side/16,row=direction*4+leader;
                var weights=Weights(errors[direction]);
                var recent=Weights(recentErrors[direction]);
                var loss=new TransferError();
                for(int d=0;d<4;d++){
                    int y=(firstBits>>d)&1;
                    double p=(1.0+correspondence[row*4+d])/(2.0+examples[row]);
                    double local=firstGroup.Probability(side,d),mirror=other.Probability(opposite,d);
                    double combined=weights.Side*local+weights.Mirror*mirror+weights.Learned*p;
                    loss.Side+=.25*Square(local-y);
                    loss.Mirror+=.25*Square(mirror-y);
                    loss.Learned+=.25*Square(p-y);
                    loss.Combined+=.25*Square(combined-y);
                    double discounted=recent.Side*local+recent.Mirror*mirror+recent.Learned*p;
                    loss.Discounted+=.25*Square(discounted-y);
                }
                // A first encounter can change only future weights.
                LastWeights=weights;LastRecentWeights=recent;
                var prior=recentErrors[direction];
                recentErrors[direction]=new TransferError{Side=Retain*prior.Side+loss.Side,
                    Mirror=Retain*prior.Mirror+loss.Mirror,Learned=Retain*prior.Learned+loss.Learned};
                errors[direction].Side+=loss.Side;
                errors[direction].Mirror+=loss.Mirror;
                errors[direction].Learned+=loss.Learned;
                LastTransfer=loss;
                transfer.Include(loss,++Transfers);
                for(int d=0;d<4;d++)correspondence[row*4+d]+=(firstBits>>d)&1;
                examples[row]++;
            }
            // Was a rising afferent spike from the other foot still
            // travelling at the end of the opening pressure sample?
            // Both histories use only completed windows with a known cue.
            readonly Evidence[] transitPool=new Evidence[32],byTransit=new Evidence[64];
            int transit=-1;
            Loss transitMean;
            internal long TransitScored {get;private set;}
            internal int? LastTransit {get;private set;}
            internal Loss? LastTransitTiming {get;private set;}
            internal Loss? MeanTransitTiming {get{return TransitScored>0?(Loss?)transitMean:null;}}
            // Capture and delivery are different clocks. At the end
            // of a packet some or all of a response can already be known.
            // These counters describe time inside a packet only.
            int held;
            internal struct Receipt {
                internal int Elapsed;
                internal bool AlreadySeen,Scored;
                internal long Prior,Surviving;
                internal double Original,Conditional;
            }
            internal Receipt? LastReceipt {get;private set;}
            internal long Buffered {get;private set;}
            internal long AlreadySeen {get;private set;}
            internal long FutureScored {get;private set;}
            internal double FutureOriginal {get;private set;}
            internal double FutureConditional {get;private set;}
            // A read at the last delivered tick, before the next sample.
            // No pending interval, no matching evidence and a measured
            // quiet interval are different states.
            internal struct Outlook {
                internal int Foot,Elapsed,NearMs;
                internal long Support;
                internal double? Near,ByEnd;
            }
            internal Outlook? Upcoming(){return AfterQuiet(0);}
            // A detached relay calculation can rule out a first pulse
            // over a known prefix. Never write that prefix into memory.
            internal Outlook? AfterQuiet(int prefix){
                if(prefix<0||prefix>PlantarAfferents.DelayMs+1)throw new ArgumentOutOfRangeException("prefix");
                if(remaining==0||first!=0||transit<0)return null;
                int age=HorizonMs-remaining;
                if(age<held||prefix>=remaining)return null;
                age+=prefix;
                var r=new Outlook{Foot=side==0?1:0,Elapsed=age,
                    NearMs=Math.Min(remaining-prefix,PlantarAfferents.DelayMs)};
                var past=byTransit[2*group+transit];
                long earlier=0,soon=0;
                for(int t=1;t<=age;t++)earlier+=past.CountAt(t);
                r.Support=past.Trials-earlier;
                if(r.Support==0)return r;
                for(int t=age+1;t<=age+r.NearMs;t++)soon+=past.CountAt(t);
                r.Near=(1.0+soon)/(2.0+r.Support);
                r.ByEnd=(1.0+past.Hits-earlier)/(2.0+r.Support);
                return r;
            }
            void RecordReceipt(Evidence past){
                var r=new Receipt{Elapsed=held,Prior=past.Trials,AlreadySeen=first>0&&first<=held};
                if(held>0)Buffered++;
                if(r.AlreadySeen){
                    AlreadySeen++;
                }else if(past.Trials>0){
                    // Score only deadlines still in the future. A prior
                    // silent window survives every prefix of this length.
                    long before=0;
                    for(int t=1;t<=held;t++)before+=past.CountAt(t);
                    r.Surviving=past.Trials-before;
                    long next=0;
                    for(int t=held+1;t<=HorizonMs;t++){
                        next+=past.CountAt(t);
                        int y=first>0&&first<=t?1:0;
                        r.Original+=Square((1.0+before+next)/(2.0+past.Trials)-y);
                        r.Conditional+=Square((1.0+next)/(2.0+r.Surviving)-y);
                    }
                    r.Original/=HorizonMs-held;r.Conditional/=HorizonMs-held;
                    r.Scored=true;FutureScored++;
                    FutureOriginal+=(r.Original-FutureOriginal)/FutureScored;
                    FutureConditional+=(r.Conditional-FutureConditional)/FutureScored;
                }
                LastReceipt=r;
            }
            void RecordTransit(){
                LastTransitTiming=null;LastTransit=null;LastReceipt=null;
                if(transit<0)return;
                LastTransit=transit;
                int key=2*group+transit;
                RecordReceipt(byTransit[key]);
                // Require both histories for this same foot and digit
                // mask. An unknown cue cannot train the no-spike case.
                if(byTransit[key].Trials>0&&byTransit[key^1].Trials>0){
                    var error=new Loss();
                    ScoreDeadlines(transitPool[group],byTransit[key],first,ref error);
                    error.Pooled/=HorizonMs;
                    error.ByLead/=HorizonMs;
                    error.Recent/=HorizonMs;
                    LastTransitTiming=error;
                    transitMean.Include(error,++TransitScored);
                }
                transitPool[group].Add(first,false);
                byTransit[key].Add(first,true);
            }
            int tonic=-1;
            Loss tonicMean;
            internal bool MayOpen(long ticks){return quiet+ticks>QuietMs;}
            internal long ContextScored {get;private set;}
            internal int LastContext {get;private set;}
            internal Loss? LastContextLoss {get;private set;}
            internal Loss? MeanContextLoss {get{return ContextScored==0?(Loss?)null:tonicMean;}}
            // Compare the same completed response with and without the
            // earlier tonic activity. First observations train both memories
            // but only repeated contexts enter this paired comparison.
            void RecordContext(){
                LastContext=tonic;LastContextLoss=null;
                if(!groupClosed||tonic<0)return;
                var context=byTonic[tonic]??(byTonic[tonic]=new DigitMemory());
                var loss=context.Record(side,group,firstBits);
                if(!loss.HasValue)return;
                var matched=loss.Value;
                matched.Pooled=LastFirstLoss.Value.ByLead;
                LastContextLoss=matched;
                tonicMean.Include(matched,++ContextScored);
            }
            Loss prediction,mean,timingMean;
            bool score;
            internal long Completed {get;private set;}
            internal long Scored {get;private set;}
            internal long Bilateral {get;private set;}
            internal int LastDelay {get;private set;}
            internal Loss? Last {get;private set;}
            internal Loss? LastTiming {get;private set;}
            internal Loss? MeanTiming {get{return Scored==0?(Loss?)null:timingMean;}}
            internal Loss? Mean {get{return Scored==0?(Loss?)null:mean;}}
            internal void Interrupt(){
                quiet=opening=remaining=first=LastDelay=0;
                transit=-1;LastTransit=null;LastTransitTiming=null;held=0;LastReceipt=null;
                followers=LastDigits=0;
                tonic=LastContext=-1;LastContextLoss=null;LastResponse=null;LastTransfer=LastWeights=LastRecentWeights=null;
                LastDigitLoss=LastFirstLoss=null;
                firstBits=0;groupClosed=false;FirstDigits=null;
                Last=LastTiming=null;
            }
            internal void Tick(int left,int right,bool endOfSample=true,int priorTonic=-1,int inFlight=-1){
                TickDelivered(left,right,endOfSample,priorTonic,inFlight,0);
            }
            internal void TickDelivered(int left,int right,bool endOfSample,int priorTonic,int inFlight,int laterMs){
                if(laterMs<0||laterMs>=HorizonMs)throw new ArgumentOutOfRangeException("laterMs");
                if(inFlight< -1||inFlight>3)throw new ArgumentOutOfRangeException("inFlight");
                if(priorTonic< -1||priorTonic>3)throw new ArgumentOutOfRangeException("priorTonic");
                if((left|right)<0||(left|right)>15)throw new ArgumentOutOfRangeException("rising");
                bool ready=quiet==QuietMs;
                int input=left|(right<<4);
                quiet=input==0?Math.Min(QuietMs,quiet+1):0;
                if(remaining>0){
                    int other=side==0?right:left;
                    followers|=other;
                    // Reconstructed ticks from one pressure sample do not
                    // establish a reliable order among its active digits.
                    if(!groupClosed){
                        firstBits|=other;
                        groupClosed=firstBits!=0&&endOfSample;
                    }
                    if(first==0&&followers!=0)first=HorizonMs-remaining+1;
                    if(--remaining==0)Complete(endOfSample);
                    return;
                }
                if(opening==0&&!ready)return;
                if(opening==0&&input!=0)tonic=priorTonic;
                opening|=input;
                if(opening==0||!endOfSample)return;
                int a=opening&15,b=opening>>4;
                opening=0;
                if(a!=0&&b!=0){Bilateral++;return;}
                side=a!=0?0:16;
                group=side+(a|b);
                transit=inFlight<0?-1:(inFlight>>(side==0?1:0))&1;
                held=laterMs;
                score=records[group].Trials>0;
                prediction=new Loss{Pooled=records[side].Probability,ByLead=records[group].Probability,
                    Recent=records[group].Recent};
                followers=first=firstBits=0;groupClosed=false;remaining=HorizonMs;
            }
            void Complete(bool sampleClosed){
                LastDelay=first;
                Last=LastTiming=null;
                bool hit=first!=0;
                if(score){
                    double y=hit?1:0;
                    var loss=new Loss{Pooled=Square(prediction.Pooled-y),
                        ByLead=Square(prediction.ByLead-y),Recent=Square(prediction.Recent-y)};
                    mean.Include(loss,++Scored);
                    Last=loss;
                    var timing=new Loss();
                    ScoreDeadlines(records[side],records[group],first,ref timing);
                    timing.Pooled/=HorizonMs;
                    timing.ByLead/=HorizonMs;
                    timing.Recent/=HorizonMs;
                    LastTiming=timing;
                    timingMean.Include(timing,Scored);
                }
                LastDigits=followers;
                LastDigitLoss=allDigits.Record(side,group,followers);
                // Conditional on a complete first response sample. A silent
                // or truncated window supplies no evidence about order.
                FirstDigits=groupClosed?(int?)firstBits:null;
                // No other observation can complete while this window is
                // open. Score against the unchanged histories before writing.
                LastTransfer=LastWeights=LastRecentWeights=null;
                CompareSides();
                ScoreResponse(sampleClosed);
                LastFirstLoss=groupClosed?firstGroup.Record(side,group,firstBits):null;
                RecordContext();
                RecordTransit();
                records[side].Add(first,false);records[group].Add(first,true);
                Completed++;
            }
        }
        // Row 0 counts all events in which this digit was eligible.
        // Rows 1..14 group leaders known from the same pressure observation.
        readonly Evidence[] evidence=new Evidence[15*4];
        readonly double[] pooled=new double[4],byLead=new double[4],recent=new double[4];
        readonly int[] firstDelay=new int[4];
        int quiet,remaining,lead,followed,opening;
        bool score;
        Loss average,timingAverage;
        internal long Completed {get;private set;}
        internal long Scored {get;private set;}
        internal Loss? Last {get;private set;}
        internal Loss? LastTiming {get;private set;}
        internal Loss? MeanTiming {get{return Scored==0?(Loss?)null:timingAverage;}}
        internal int LastLead {get;private set;}
        internal int LastFollowers {get;private set;}
        internal Loss? Mean {get{return Scored==0?(Loss?)null:average;}}
        internal void Interrupt(){
            // A gap supplies neither a positive nor a negative example.
            quiet=remaining=lead=followed=opening=0;
            LastLead=LastFollowers=0;
            Last=LastTiming=null;LastPair=null;
            Array.Clear(firstDelay,0,firstDelay.Length);
        }
        // Interpolated ticks up to a pressure sample share its endpoint.
        // Freeze at its last grid tick. No part of that same sample can
        // supply an outcome, even when it contains several distinct rises.
        internal void Tick(int rising,bool endOfSample=true){
            if(rising<0||rising>15)throw new ArgumentOutOfRangeException("rising");
            bool ready=quiet==QuietMs;
            quiet=rising==0?Math.Min(QuietMs,quiet+1):0;
            if(remaining>0){
                int fresh=rising&~(followed|lead);
                if(fresh!=0)for(int d=0;d<4;d++)
                    if((fresh&(1<<d))!=0)firstDelay[d]=HorizonMs-remaining+1;
                followed|=rising;
                if(--remaining==0)Complete();
                return;
            }
            if(opening==0&&!ready)return;
            opening|=rising;
            if(opening==0||!endOfSample)return;
            lead=opening;opening=0;
            if(lead==15)return;
            Array.Clear(firstDelay,0,firstDelay.Length);
            followed=0;remaining=HorizonMs;
            score=true;
            for(int d=0;d<4;d++){
                if((lead&(1<<d))!=0)continue;
                Evidence local=evidence[lead*4+d];
                if(local.Trials==0)score=false;
                pooled[d]=evidence[d].Probability;
                byLead[d]=local.Probability;
                recent[d]=local.Recent;
            }
        }
        static double Square(double x){return x*x;}
        // All three histories are unchanged from the opening tick.
        // Each deadline asks whether the digit has responded by then.
        // The last deadline reproduces the original binary comparison.
        void ScoreTiming(int digit,ref Loss timing){
            ScoreDeadlines(evidence[digit],evidence[lead*4+digit],firstDelay[digit],ref timing);
        }
        static void ScoreDeadlines(Evidence all,Evidence local,int first,ref Loss timing){
            long count=0,localCount=0;
            double localMass=0;
            for(int ms=1;ms<=HorizonMs;ms++){
                count+=all.CountAt(ms);
                localCount+=local.CountAt(ms);
                localMass+=local.WeightAt(ms);
                double y=first>0&&first<=ms?1:0;
                timing.Pooled+=Square((1.0+count)/(2.0+all.Trials)-y);
                timing.ByLead+=Square((1.0+localCount)/(2.0+local.Trials)-y);
                timing.Recent+=Square((1+localMass)/(2+local.Weight)-y);
            }
        }
        // Same initial digit group, same two eligible followers, four
        // possible outcomes. A pair means both responded within the
        // horizon. Their spikes need not have shared a millisecond.
        internal struct PairLoss {
            internal double Independent,Joint;
            internal long Pairs;
        }
        readonly long[] together=new long[15*6];
        PairLoss pairMean;
        internal long PairScored {get;private set;}
        internal PairLoss? LastPair {get;private set;}
        internal PairLoss? MeanPair {get{return PairScored==0?(PairLoss?)null:pairMean;}}
        static double CategoryLoss(double left,double right,double both,int outcome){
            return Square(1-left-right+both-(outcome==0?1:0))+
                Square(left-both-(outcome==1?1:0))+Square(right-both-(outcome==2?1:0))+
                Square(both-(outcome==3?1:0));
        }
        void ComparePairs(){
            LastPair=null;
            int k=lead*6;
            var losses=new PairLoss();
            for(int i=0;i<3;i++)for(int j=i+1;j<4;j++,k++){
                int a=1<<i,b=1<<j;
                if((lead&(a|b))!=0)continue;
                int outcome=((followed&a)==0?0:1)+((followed&b)==0?0:2);
                // One half-count per cell gives exactly the existing
                // single-digit probabilities as marginals. No history
                // changes between the opening and this completed event.
                if(score){
                    double x=byLead[i],y=byLead[j];
                    double joint=(together[k]+.5)/(evidence[lead*4+i].Trials+2.0);
                    losses.Independent+=CategoryLoss(x,y,x*y,outcome);
                    losses.Joint+=CategoryLoss(x,y,joint,outcome);
                    losses.Pairs++;
                }
                if(outcome==3)together[k]++;
            }
            if(losses.Pairs==0)return;
            losses.Independent/=losses.Pairs;losses.Joint/=losses.Pairs;
            LastPair=losses;
            // Each completed event weighs once even when three pairs
            // were observable under the same initial load.
            PairScored++;
            pairMean.Pairs+=losses.Pairs;
            pairMean.Independent+=(losses.Independent-pairMean.Independent)/PairScored;
            pairMean.Joint+=(losses.Joint-pairMean.Joint)/PairScored;
        }
        void Complete(){
            ComparePairs();
            // Repeated spikes on one digit count once. Leaders are never targets.
            LastLead=lead;
            LastFollowers=followed&~lead;
            int n=0;
            var loss=new Loss();var timing=new Loss();
            for(int d=0;d<4;d++){
                if((lead&(1<<d))!=0)continue;
                double y=(followed&(1<<d))!=0?1:0;
                loss.Pooled+=Square(pooled[d]-y);
                loss.ByLead+=Square(byLead[d]-y);
                loss.Recent+=Square(recent[d]-y);
                if(score)ScoreTiming(d,ref timing);
                n++;
            }
            Last=LastTiming=null;
            if(score){
                loss.Pooled/=n;loss.ByLead/=n;loss.Recent/=n;
                Last=loss;
                average.Include(loss,++Scored);
                int bins=n*HorizonMs;
                timing.Pooled/=bins;timing.ByLead/=bins;timing.Recent/=bins;
                LastTiming=timing;
                timingAverage.Include(timing,Scored);
            }
            for(int d=0;d<4;d++){
                if((lead&(1<<d))!=0)continue;
                evidence[d].Add(firstDelay[d],false);
                evidence[lead*4+d].Add(firstDelay[d],true);
            }
            Completed++;
        }
    }
}
