using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    public sealed class ReappearanceEstimate
    {
        [XmlAttribute] public int Kind;
        [XmlAttribute] public double Evidence,Matches,Loss;
        public ReturnHistory History;
        internal double Probability {get{return History==null?(1+Matches)/(2+Evidence):History.Prediction;}}
    }

    // Alternative starting points for the current appearance statistics.
    // These are competing explanations of the same reveals, not extra trials.
    public sealed class ReturnHistory
    {
        const int Oldest=7;
        const double Change=.005,Limit=40;
        [XmlAttribute] public double[] Weight,Hits;
        [XmlAttribute] public double Tail;
        static ReturnHistory Empty(){
            return new ReturnHistory{Weight=new double[Oldest+1],Hits=new double[Oldest+1]};
        }
        double Count(int i){return i==Oldest?Tail:i+1;}
        double Mean(int i){return (1+Hits[i])/(2+Count(i));}
        internal double Prediction {get{
            // A proposed change must predict another reveal before it can
            // compete. Continuing histories already include the newest trial.
            double mass=0,sum=0;
            for(int i=1;i<=Oldest;i++){mass+=Weight[i];sum+=Weight[i]*Mean(i);}
            return mass>0?sum/mass:Mean(0);
        }}
        internal static ReturnHistory Advance(ReappearanceEstimate entry,double fraction){
            var prior=entry.History;
            if(prior==null&&entry.Evidence>0){
                // Old saves have one aggregate, not a known order of reveals.
                prior=Empty();prior.Tail=entry.Evidence;
                prior.Weight[Oldest]=1;prior.Hits[Oldest]=entry.Matches;
            }
            return Advance(prior,fraction);
        }
        internal static ReturnHistory Advance(ReturnHistory prior,double fraction){
            var next=Empty();
            next.Weight[0]=Change*.5;
            next.Hits[0]=fraction;
            double total=next.Weight[0];
            if(prior==null){next.Weight[0]=1;return next;}
            for(int i=0;i<=Oldest;i++){
                if(prior.Weight[i]==0)continue;
                double p=prior.Mean(i);
                // Simultaneous objects split one unit of log likelihood.
                double fit=fraction==1?p:fraction==0?1-p:Math.Pow(p,fraction)*Math.Pow(1-p,1-fraction);
                double w=(1-Change)*prior.Weight[i]*fit;
                double n=prior.Count(i),keep=Math.Min(1,(Limit-1)/n);
                double count=n*keep+1,hits=prior.Hits[i]*keep+fraction;
                total+=w;
                int j=Math.Min(Oldest,i+1);
                if(next.Weight[j]>0){
                    // Pool the oldest alternatives, preserving their combined
                    // prediction and mean evidence without storing a sequence.
                    double a=w/(next.Weight[j]+w);
                    double p0=next.Mean(j),average=p0+a*((1+hits)/(2+count)-p0);
                    next.Tail+=a*(count-next.Tail);
                    next.Hits[j]=Math.Max(0,Math.Min(next.Tail,average*(2+next.Tail)-1));
                }else{
                    next.Hits[j]=hits;
                    if(j==Oldest)next.Tail=count;
                }
                next.Weight[j]+=w;
            }
            for(int i=0;i<=Oldest;i++)next.Weight[i]/=total;
            return next;
        }
        internal bool Valid(){
            if(Weight==null||Hits==null||Weight.Length!=Oldest+1||Hits.Length!=Oldest+1||
                !(Tail>=0&&Tail<=Limit+1e-9)||!(Weight[0]>0)||
                (Weight[Oldest]>0?Tail<1:Tail!=0))return false;
            double total=0;
            for(int i=0;i<=Oldest;i++){
                if(!(Weight[i]>=0&&Weight[i]<=1&&Hits[i]>=0&&Hits[i]<=Count(i)+1e-9)||
                    Weight[i]==0&&Hits[i]!=0)return false;
                total+=Weight[i];
            }
            return Math.Abs(total-1)<1e-9;
        }
    }

    public class PairedForecastScore
    {
        [XmlAttribute] public double Checks,WeightSquares,Advantage,GapSecond;
        internal bool Useful {get{return Checks>2&&OutcomeCalibration.PairedAdvantage(Checks,WeightSquares,Advantage,GapSecond)>0;}}
        internal void Record(double? gain){
            RecordWeighted(gain.GetValueOrDefault(),gain.HasValue?1:0);
        }
        internal void RecordWeighted(double gap,double count){
            Checks=.95*Checks+count;
            WeightSquares=.95*.95*WeightSquares+count*count;
            Advantage=.95*Advantage+count*gap;
            GapSecond=.95*GapSecond+count*gap*gap;
        }
        internal bool ValidScore(double total){
            return Checks>=0&&Checks<=total+1e-10&&WeightSquares>=0&&WeightSquares<=Checks&&
                (Checks==0?WeightSquares==0:WeightSquares>0)&&Advantage>=-3*Checks&&Advantage<=Checks&&
                GapSecond>=0&&GapSecond<=9*Checks&&Advantage*Advantage<=Checks*GapSecond+1e-10;
        }
    }
    // Keep the existing XML type for apparent-area records.
    public class AreaForecastScore : PairedForecastScore {}

    // Learn whether the projected size before a cover predicts the change
    // on return. Only normalized moments survive, never boxes or images.
    public sealed class AreaScaleEstimate : AreaForecastScore
    {
        [XmlAttribute] public double Mass,Smallest,Largest,Size,Delta,SizeVariance,DeltaVariance,Covariance,Resolution;
        public AreaForecastScore Positive,Negative;
        static double Measure(System.Windows.Rect bounds,out double radius){
            double size=Math.Sqrt(RoomItem.AreaIn(bounds).Value);
            double low=Math.Sqrt(Math.Max(0,bounds.Left)*Math.Max(0,bounds.Top));
            double high=Math.Min(1,Math.Sqrt(bounds.Right*bounds.Bottom));
            radius=Math.Max(size-low,high-size);
            return size;
        }
        internal double? Estimate(System.Windows.Rect bounds,out bool supported){
            supported=false;
            if(bounds.IsEmpty||Mass<3||SizeVariance<=Math.Max(Resolution,1e-14))return null;
            double radius,size=Measure(bounds,out radius),offset=size-Size;
            if(size+radius<Smallest||size-radius>Largest)return null;
            // Avoid extrapolating far beyond the observed sizes, or
            // inferring a direction from a subpixel size difference.
            if(radius*radius>=SizeVariance||offset*offset>6.25*SizeVariance)return null;
            double slope=Covariance/SizeVariance;
            double value=Delta+slope*offset;
            if(Math.Abs(value)<=Math.Abs(slope)*radius)return null;
            var sign=value>0?Positive:Negative;
            supported=Useful&&sign!=null&&sign.Useful;
            return Math.Max(-1,Math.Min(1,value));
        }
        internal void Learn(System.Windows.Rect bounds,double outcome,double? forecast,double? baseline,double mean){
            // All estimates were frozen on cover onset. Require a gain over
            // no change, the class forecast and the unconditional mean of
            // these same single-object trials. A better intercept alone
            // must not be attributed to the size relationship.
            double? gain=null;
            if(forecast.HasValue&&baseline.HasValue){
                double error=outcome-forecast.Value,other=outcome-baseline.Value;
                double unscaled=outcome-mean;
                gain=(Math.Min(unscaled*unscaled,Math.Min(outcome*outcome,other*other))-error*error)/4;
                if(forecast>0&&Positive==null)Positive=new AreaForecastScore();
                if(forecast<0&&Negative==null)Negative=new AreaForecastScore();
            }
            Record(gain);
            if(Positive!=null)Positive.Record(forecast>0?gain:null);
            if(Negative!=null)Negative.Record(forecast<0?gain:null);
            double radius,size=Measure(bounds,out radius),dx=size-Size,dy=outcome-Delta;
            Smallest=Mass==0?size:Math.Min(size,Smallest);
            Largest=Math.Max(size,Largest);
            Mass=.95*Mass+1;
            double rate=1/Mass,keep=1-rate;
            SizeVariance=keep*(SizeVariance+rate*dx*dx);
            DeltaVariance=keep*(DeltaVariance+rate*dy*dy);
            Covariance=keep*(Covariance+rate*dx*dy);
            Resolution=keep*Resolution+rate*radius*radius;
            Size+=rate*dx;Delta+=rate*dy;
        }
        internal bool Valid(double total){
            return Mass>=1&&Mass<=total+1e-9&&Smallest>0&&Smallest<=Size+1e-12&&
                Size<=Largest+1e-12&&Largest<=1&&Math.Abs(Delta)<=1&&
                SizeVariance>=0&&SizeVariance<=(Size-Smallest)*(Largest-Size)+1e-10&&
                DeltaVariance>=0&&DeltaVariance<=1-Delta*Delta+1e-10&&
                Math.Abs(Covariance)<=Math.Sqrt(SizeVariance*DeltaVariance)+1e-12&&
                Resolution>=0&&Resolution<=1&&ValidScore(Mass)&&
                (Positive==null||Positive.ValidScore(Checks))&&(Negative==null||Negative.ValidScore(Checks))&&
                Math.Abs((Positive==null?0:Positive.Checks)+(Negative==null?0:Negative.Checks)-Checks)<1e-9;
        }
    }

    public sealed class ApparentAreaEstimate : AreaForecastScore
    {
        [XmlAttribute] public int Kind;
        [XmlAttribute] public double Evidence,Change,Loss;
        public AreaForecastScore Larger,Smaller;
        public AreaScaleEstimate Scale;
        internal double Forecast {get{return Change/(1+Evidence);}}
        internal bool Supported {get{
            var history=Change>0?Larger:Change<0?Smaller:null;
            return history!=null&&history.Useful&&Useful;
        }}
        internal void CheckDirection(double prediction,double gap){
            Record(gap);
            if(prediction>0&&Larger==null)Larger=new AreaForecastScore();
            if(prediction<0&&Smaller==null)Smaller=new AreaForecastScore();
            if(Larger!=null)Larger.Record(prediction>0?(double?)gap:null);
            if(Smaller!=null)Smaller.Record(prediction<0?(double?)gap:null);
        }
        internal bool Valid(){
            return Kind>0&&Kind<80&&Evidence>=1&&Evidence<=20.000001&&Math.Abs(Change)<=Evidence&&
                Loss>=0&&Loss<=4*Evidence&&ValidScore(Evidence)&&(Scale==null||Scale.Valid(Evidence))&&
                (Larger==null||Larger.ValidScore(Checks))&&
                (Smaller==null||Smaller.ValidScore(Checks))&&
                (Larger==null?0:Larger.Checks)+(Smaller==null?0:Smaller.Checks)<=Checks+1e-10;
        }
    }

    // Only the outcome of an observable reveal is retained across sessions.
    // Loss is the squared error of the probability stored when the cover arrived.
    public sealed partial class ObjectContinuity
    {
        public List<ReappearanceEstimate> Classes=new List<ReappearanceEstimate>(),Outlines=new List<ReappearanceEstimate>();
        public List<ReappearanceEstimate> Colours=new List<ReappearanceEstimate>(),Supports=new List<ReappearanceEstimate>();
        public List<ApparentAreaEstimate> Areas=new List<ApparentAreaEstimate>();
        public bool ShouldSerializeAreas(){return Areas.Count>0;}
        internal double? PredictAreaChange(int kind){
            var entry=Areas.Find(e=>e.Kind==kind);
            return entry==null?(double?)null:entry.Forecast;
        }
        internal void ScoreArea(int kind,double change,double? forecast){
            double error=change-forecast.GetValueOrDefault();
            ScoreArea(kind,change,forecast,error*error);
        }
        internal ApparentAreaEstimate ScoreArea(int kind,double change,double? forecast,double meanSquaredError){
            var entry=Areas.Find(e=>e.Kind==kind);
            if(entry==null){entry=new ApparentAreaEstimate{Kind=kind};Areas.Add(entry);}
            entry.Evidence=.95*entry.Evidence+1;
            entry.Change=.95*entry.Change+change;
            entry.Loss=.95*entry.Loss+meanSquaredError;
            if(forecast.HasValue)entry.CheckDirection(forecast.Value,forecast.Value*(2*change-forecast.Value));
            return entry;
        }
        public bool ShouldSerializeOutlines(){return Outlines.Count>0;}
        public bool ShouldSerializeColours(){return Colours.Count>0;}
        public bool ShouldSerializeSupports(){return Supports.Count>0;}
        internal static int Interval(double seconds){return seconds<1?1:seconds<3?2:3;}
        internal bool HasSupportEvidence(double seconds){return Supports.Any(e=>e.Kind==Interval(seconds));}
        internal double ExpectSupport(double seconds){return Prediction(Supports,Interval(seconds));}
        internal double Predict(int kind){return Prediction(Classes,kind);}
        internal double PredictOutline(int kind){return Prediction(Outlines,kind);}
        internal double PredictColour(int kind){return Prediction(Colours,kind);}
        static double Prediction(List<ReappearanceEstimate> entries,int kind){
            var entry=entries.Find(e=>e.Kind==kind);
            return entry==null?.5:entry.Probability;
        }
        internal void Score(int kind,bool match,double expected){Update(Classes,kind,match?1:0,expected);}
        internal static void Update(List<ReappearanceEstimate> entries,int kind,double matchedFraction,double expected,bool appearance=true){
            var entry=entries.Find(e=>e.Kind==kind);
            if(entry==null){entry=new ReappearanceEstimate{Kind=kind};entries.Add(entry);}
            if(appearance)entry.History=ReturnHistory.Advance(entry,matchedFraction);
            double missError=expected,hitError=1-expected;
            entry.Evidence=.95*entry.Evidence+1;
            entry.Matches=.95*entry.Matches+matchedFraction;
            entry.Loss=.95*entry.Loss+matchedFraction*(hitError*hitError)+(1-matchedFraction)*(missError*missError);
        }
        internal bool Valid(){return Valid(Classes)&&Valid(Outlines)&&Valid(Colours)&&Valid(Supports)&&Supports.All(e=>e.Kind<=3&&e.History==null)&&
            ValidSupportContexts()&&ValidTimings()&&
            Areas!=null&&Areas.Count<80&&Areas.All(e=>e!=null&&e.Valid())&&Areas.Select(e=>e.Kind).Distinct().Count()==Areas.Count;}
        static bool Valid(List<ReappearanceEstimate> entries){
            return entries!=null&&entries.Count<80&&entries.All(e=>e!=null&&e.Kind>0&&e.Kind<80&&
                e.Evidence>=1&&e.Evidence<=20.000001&&e.Matches>=0&&e.Matches<=e.Evidence&&
                e.Loss>=0&&e.Loss<=e.Evidence&&(e.History==null||e.History.Valid()))&&
                entries.Select(e=>e.Kind).Distinct().Count()==entries.Count;
        }
    }

    // The short-lived trace is held by the sensory session. Positions are in
    // the fixed room camera's coordinates. The renderer never supplies the
    // contents behind a cover, and a prediction never enters the visible set.
    internal sealed class CoveredObjects
    {
        [Flags]
        enum Feature { None=0,Outline=1,Colour=2,Joint=4,Area=8 }
        static readonly TimeSpan Confirmation=TimeSpan.FromMilliseconds(200);
        sealed class Trace
        {
            public RoomItem Earlier,Before;
            public readonly List<RoomItem> Returns=new List<RoomItem>();
            // A neighbouring return may finish or drop out before this one.
            // Retain only its competing locations, never its appearance.
            HashSet<Rectangle> alternatives;
            public Rectangle LastLocation;
            bool Competes(Rectangle bounds,Rectangle other){
                return SamePlace(other,bounds)||SpansPair(bounds,Before.Bounds,other);
            }
            public bool FitsAlternative(Rectangle bounds,Trace[] together){
                if(together!=null)foreach(var other in together)
                    if(other!=this&&Competes(bounds,other.Before.Bounds))return true;
                if(alternatives!=null)foreach(var other in alternatives)
                    if(Competes(bounds,other))return true;
                return false;
            }
            public void RememberAlternatives(Trace[] together,DateTime stamp){
                if(LastSample!=stamp)return;
                foreach(var other in together){
                    if(other==this)continue;
                    if(alternatives==null)alternatives=new HashSet<Rectangle>();
                    alternatives.Add(other.Before.Bounds);
                    // A distinct neighbour may have shifted since the cover.
                    // An overlap already present in both readings cannot
                    // distinguish the two on a later frame.
                    if(other.LastSample==stamp&&!SamePlace(LastLocation,other.LastLocation))
                        alternatives.Add(other.LastLocation);
                }
            }
            public MatchCount OutlineAgreement,ColourAgreement;
            public DateTime Started,Revealed,FirstSample,LastSample;
            DateTime lastClear,lastCamera;
            public void ClearFrame(SpatialFrame frame,DateTime previous){
                if(Revealed==DateTime.MinValue)Revealed=frame.At;
                // Two fresh views can be farther apart than the lifetime of
                // a single rendering. Check continuity on both clocks: a
                // redraw of the same pixels cannot bridge a camera outage.
                else if(lastClear!=previous||!CareReading.Recent(frame.At,lastClear,CameraTimeline.SightTimeout)||
                    !CareReading.Recent(frame.CameraAt,lastCamera,CameraTimeline.SightTimeout))return;
                lastClear=frame.At;lastCamera=frame.CameraAt;
            }
            public bool CanSample(DateTime stamp,DateTime latest){
                if(!CareReading.Recent(stamp,Revealed,3))return false;
                // After a break only a delayed result captured in the first
                // uninterrupted interval can finish the comparison.
                if(lastClear!=latest)return stamp<=lastCamera;
                return stamp<=lastClear||CareReading.Recent(stamp,lastClear,.75)&&
                    CareReading.Recent(stamp,lastCamera,CameraTimeline.SightTimeout);
            }
            public RevealPrediction Timing;
            public ColourPrediction HueContext;
            public RevealPlace.Trial Place;
            public double? WithoutPlace(double clock){
                return HueContext.Estimate(clock)??(Timing.Supported?Timing.Estimate(clock):null);
            }
            public DateTime FirstFull,LastFull;
            public bool Interrupted;
            public double Duration {get{return (LastFull-FirstFull).TotalSeconds;}}
            public void FullFrame(DateTime at){
                if(FirstFull==DateTime.MinValue)FirstFull=at;
                LastFull=at;
                Covered=true;
            }
            DateTime firstOutline,firstColour,firstJoint,firstSizedOutline,firstSizedColour;
            public Feature Scored;
            public bool Covered,ColourBefore,OutlineBefore,ColourConflict,OutlineConflict;
            public double Forecast,OutlineForecast,ColourForecast;
            public System.Windows.Rect PriorExtents;
            public double? AreaForecast,ScaleForecast;
            public AreaTiming.Trial TimedArea;
            public bool AreaSupported,ScaleSupported;
            public double ScaleMean;
            // Null means that no whole boundary has been seen. An empty
            // intersection means that measured boundaries disagree.
            public System.Windows.Rect? ReturnExtents;
            public int Width,Height;
            // The neighbour need not have been visible before the cover.
            // Keep the two boxes from the same exposure together. Combining
            // positions from different times could invent a pair in motion.
            Dictionary<Rectangle,HashSet<Rectangle>> pairs;
            bool CheckPair(Rectangle focus,Rectangle neighbour){
                if(focus==neighbour)return true;
                // Any later box matching the focus has at most this much
                // overhang on either axis. Ignore far parts of the scene.
                const double margin=1/PlaceOverlap-1;
                if(neighbour.Left>=focus.Right+margin*focus.Width||neighbour.Right<=focus.Left-margin*focus.Width||
                    neighbour.Top>=focus.Bottom+margin*focus.Height||neighbour.Bottom<=focus.Top-margin*focus.Height)return true;
                if(2*Pixels(Rectangle.Intersect(focus,neighbour))>=Math.Min(Pixels(focus),Pixels(neighbour)))return true;
                // A former single box may now have split. The pre-cover
                // box alone cannot reveal a split after the object moved.
                foreach(var prior in Returns)
                    if(SpansPair(prior.Bounds,focus,neighbour))return false;
                if(pairs==null)pairs=new Dictionary<Rectangle,HashSet<Rectangle>>();
                HashSet<Rectangle> neighbours;
                if(!pairs.TryGetValue(focus,out neighbours))pairs[focus]=neighbours=new HashSet<Rectangle>();
                neighbours.Add(neighbour);
                return true;
            }
            public bool CompareEarlierReturns(RoomItem item,RoomItem[] seen){
                if(pairs!=null)foreach(var pair in pairs)
                    foreach(var neighbour in pair.Value)
                        if(SpansPair(item.Bounds,pair.Key,neighbour))return false;
                foreach(var other in seen){
                    if(other.Twins==null){
                        if(!CheckPair(item.Bounds,other.Bounds))return false;
                    }else foreach(var member in other.Twins)
                        if(!CheckPair(item.Bounds,member.Bounds))return false;
                }
                // Every measured member of this short settling interval
                // must agree. Two views may each fit the first but describe
                // incompatible locations, outlines or colours.
                foreach(var prior in Returns){
                    if(!SamePlace(prior.Bounds,item.Bounds))return false;
                    if(prior.UnresolvedAt(item.Bounds)||item.UnresolvedAt(prior.Bounds))return false;
                    if((prior.AppearanceDeferred||item.AppearanceDeferred)&&prior.Class!=item.Class)return false;
                    if(OutlineBefore&&!OutlineConflict&&HasOutline(prior)&&HasOutline(item)&&
                        !Silhouette.Agree(prior.Contour,item.Contour))OutlineConflict=true;
                    if(ColourBefore&&!ColourConflict&&HasColour(prior)&&HasColour(item)&&
                        !SameColour(prior,item))ColourConflict=true;
                }
                return true;
            }
            static bool Confirmed(ref DateTime first,DateTime stamp){
                if(first==DateTime.MinValue)first=stamp;
                return stamp-first>=Confirmation;
            }
            bool AreaPending {get{
                return (Scored&Feature.Area)==0&&!PriorExtents.IsEmpty&&
                    (!ReturnExtents.HasValue||!ReturnExtents.Value.IsEmpty);
            }}
            public bool ObserveExtent(RoomItem item){
                if(!AreaPending)return false;
                var range=item.ExtentRange;
                if(range.IsEmpty)return false;
                ReturnExtents=ReturnExtents.HasValue?System.Windows.Rect.Intersect(ReturnExtents.Value,range):range;
                return !ReturnExtents.Value.IsEmpty;
            }
            public Feature CompareReturn(RoomItem item,DateTime stamp,bool sized){
                bool outline=OutlineBefore&&!OutlineConflict&&HasOutline(item);
                bool colour=ColourBefore&&!ColourConflict&&HasColour(item);
                Feature observed=Feature.None;
                if(outline){
                    OutlineAgreement.Add(Silhouette.Agree(Earlier.Contour,item.Contour));
                    OutlineAgreement.Add(Silhouette.Agree(Before.Contour,item.Contour));
                    if(Confirmed(ref firstOutline,stamp))observed|=Feature.Outline;
                    if(sized&&Confirmed(ref firstSizedOutline,stamp))observed|=Feature.Area;
                }
                if(colour){
                    ColourAgreement.Add(SameColour(Earlier,item));
                    ColourAgreement.Add(SameColour(Before,item));
                    if(Confirmed(ref firstColour,stamp))observed|=Feature.Colour;
                    // A clipped patch can confirm hue, but neither starts
                    // nor finishes a pair of whole-object measurements.
                    if(sized&&Confirmed(ref firstSizedColour,stamp))observed|=Feature.Area;
                }
                // A colour-only capture and an outline-only capture cannot
                // establish that both features belonged to the same return.
                if(outline&&colour&&Confirmed(ref firstJoint,stamp))observed|=Feature.Joint;
                return observed&~Scored;
            }
            public bool Complete {get{
                bool shape=OutlineBefore&&!OutlineConflict,hue=ColourBefore&&!ColourConflict;
                if((shape||hue)&&AreaPending)return false;
                return (!shape||(Scored&Feature.Outline)!=0)&&(!hue||(Scored&Feature.Colour)!=0)&&
                    (!shape||!hue||(Scored&Feature.Joint)!=0);
            }}
        }
        struct MatchCount
        {
            int seen,matches;
            public void Add(bool matched){seen++;if(matched)matches++;}
            public bool? Unanimous {get{
                if(seen==0||matches!=0&&matches!=seen)return null;
                return matches==seen;
            }}
            public void Score(List<ReappearanceEstimate> entries,int kind,double forecast){
                if(seen>0)ObjectContinuity.Update(entries,kind,(double)matches/seen,forecast);
            }
        }
        sealed class RevealEncounter
        {
            public Trace Origin;
            public Feature Measured;
            public MatchCount Colours,Outlines,Joint;
            public int AreaCount;
            Trace sized;
            public double Change,ErrorSquares;
            public bool SharesViews(Trace other){
                return Origin.Before.Class==other.Before.Class&&Origin.Started==other.Started&&
                    Origin.Revealed==other.Revealed&&Origin.FirstSample==other.FirstSample&&Origin.AreaForecast==other.AreaForecast&&
                    Origin.ColourForecast==other.ColourForecast&&Origin.OutlineForecast==other.OutlineForecast&&Origin.Forecast==other.Forecast;
            }
            public void AddArea(Trace member,double change){
                double error=change-Origin.AreaForecast.GetValueOrDefault();
                sized=member;
                AreaCount++;
                Change+=change;
                ErrorSquares+=error*error;
            }
            public void Score(ObjectContinuity memory){
                int kind=Origin.Before.Class;
                Outlines.Score(memory.Outlines,kind,Origin.OutlineForecast);
                Colours.Score(memory.Colours,kind,Origin.ColourForecast);
                Joint.Score(memory.Classes,kind,Origin.Forecast);
                // Ambiguous simultaneous timings cannot be paired with a
                // single member's outcome. Keep their pooled score above.
                var match=Joint.Unanimous;
                if(match.HasValue&&!Origin.Interrupted){
                    if(Origin.Place!=null&&Origin.Duration>0&&Origin.Duration<=12){
                        double clock=RevealPrediction.Clock(Origin.Duration);
                        Origin.Place.Finish(clock,match.Value,Origin.Forecast,Origin.WithoutPlace(clock));
                    }
                    memory.LearnTiming(kind,Origin.Timing,Origin.Duration,Origin.Forecast,match.Value,Origin.HueContext);
                }
                if(AreaCount==0)return;
                var area=memory.ScoreArea(kind,Change/AreaCount,Origin.AreaForecast,ErrorSquares/AreaCount);
                // Multiple simultaneous returns share one class observation.
                // Never assign their mean outcome to an individual size.
                if(AreaCount!=1)return;
                if(sized.TimedArea!=null&&!sized.Interrupted)
                    sized.TimedArea.Finish(sized.Duration,Change,sized.AreaForecast,sized.ScaleForecast);
                if(area.Scale==null)area.Scale=new AreaScaleEstimate();
                area.Scale.Learn(sized.PriorExtents,Change,sized.ScaleForecast,sized.AreaForecast,sized.ScaleMean);
            }
        }
        readonly List<Trace> traces=new List<Trace>();
        readonly RevealPlace places=new RevealPlace();
        readonly AreaTiming areaTiming=new AreaTiming();
        DateTime frameAt,lastOpen,cameraAt;
        internal void Clear(){traces.Clear();places.Clear();areaTiming.Clear();frameAt=lastOpen=cameraAt=DateTime.MinValue;}
        bool SharedLocation(Trace candidate){
            return traces.Any(other=>other!=candidate&&SamePlace(candidate.Before.Bounds,other.Before.Bounds));
        }
        internal int[] Hidden(DateTime now){
            if(lastOpen!=frameAt||!CareReading.Recent(now,frameAt,1))return new int[0];
            return traces.Where(t=>t.Covered&&t.Revealed==DateTime.MinValue&&!SharedLocation(t))
                .Select(t=>t.Before.Class).Distinct().OrderBy(k=>k).ToArray();
        }
        internal double? HiddenAreaForecast(int kind,DateTime now){
            if(lastOpen!=frameAt||!CareReading.Recent(now,frameAt,1))return null;
            var matches=traces.Where(t=>t.Before.Class==kind&&t.Covered&&t.Revealed==DateTime.MinValue).Take(2).ToArray();
            if(matches.Length!=1||matches[0].PriorExtents.IsEmpty||SharedLocation(matches[0]))return null;
            var trace=matches[0];
            if(trace.TimedArea!=null&&!trace.Interrupted&&trace.LastFull==frameAt){
                var timed=trace.TimedArea.Estimate(trace.Duration);
                if(timed.HasValue)return timed;
            }
            if(trace.ScaleSupported)return trace.ScaleForecast;
            return trace.AreaSupported?trace.AreaForecast:null;
        }
        internal double? HiddenAppearanceForecast(int kind,DateTime now){
            if(lastOpen!=frameAt||!CareReading.Recent(now,frameAt,1))return null;
            var matches=traces.Where(t=>t.Before.Class==kind&&t.Covered&&t.Revealed==DateTime.MinValue).Take(2).ToArray();
            if(matches.Length!=1||SharedLocation(matches[0]))return null;
            var trace=matches[0];
            if(trace.Interrupted||!trace.OutlineBefore||!trace.ColourBefore||
                trace.LastFull!=frameAt||trace.Duration<=0)return null;
            double x=RevealPrediction.Clock(trace.Duration);
            return (trace.Place==null?null:trace.Place.Estimate(x))??trace.WithoutPlace(x);
        }
        static bool Measured(RoomItem item){
            return item.Twins==null&&(HasOutline(item)||HasColour(item));
        }
        static bool HasOutline(RoomItem item){return item.Contour!=null&&item.Contour.Length==Silhouette.Width;}
        static bool HasColour(RoomItem item){return Appearance.Measured(item.Attributes,0);}
        static bool SameColour(RoomItem a,RoomItem b){
            return Appearance.SameHue(a.Attributes,b.Attributes);
        }
        static double Overlap(Rectangle a,Rectangle b){
            var joint=Rectangle.Intersect(a,b);
            double overlap=(double)joint.Width*joint.Height;
            double union=(double)a.Width*a.Height+(double)b.Width*b.Height-overlap;
            return union>0?overlap/union:0;
        }
        const double PlaceOverlap=.45;
        static bool SamePlace(Rectangle a,Rectangle b){return Overlap(a,b)>=PlaceOverlap;}
        static double Pixels(Rectangle box){return (double)box.Width*box.Height;}
        // A single box around unequal objects can match only the larger
        // one by intersection over union. Test the outer bounds too. Require
        // a majority of each part separately, excluding their shared pixels.
        static bool SpansPair(Rectangle whole,Rectangle primary,Rectangle other){
            if(primary==other||!whole.IntersectsWith(other))return false;
            var a=Rectangle.Intersect(whole,primary);
            var b=Rectangle.Intersect(whole,other);
            double shared=Pixels(Rectangle.Intersect(a,b));
            if(Pixels(a)-shared<=.5*Pixels(primary)||Pixels(b)-shared<=.5*Pixels(other))return false;
            return Overlap(whole,Rectangle.Union(primary,other))>Overlap(whole,primary);
        }
        // The inverse ambiguity: an earlier single detection could have
        // covered two separate members now visible in the same frame.
        static bool SplitAt(Rectangle place,RoomItem found,RoomItem[] seen){
            if(found==null)return false;
            foreach(var item in seen){
                if(item.Twins==null){
                    if(SpansPair(place,found.Bounds,item.Bounds))return true;
                }else foreach(var member in item.Twins)
                    if(SpansPair(place,found.Bounds,member.Bounds))return true;
            }
            return false;
        }
        static bool ConsiderAt(Rectangle place,RoomItem candidate,ref RoomItem found){
            if(!SamePlace(place,candidate.Bounds))return true;
            if(candidate.UnresolvedAt(place)||candidate.UnresolvedAt(candidate.Bounds))return false;
            bool located=candidate.AppearanceDeferred&&!candidate.Clipped&&candidate.VisibleExtent.HasValue;
            if(found!=null||!Measured(candidate)&&!located)return false;
            found=candidate;return true;
        }
        static RoomItem SingleAt(Rectangle place,RoomItem[] seen){
            RoomItem found=null;
            foreach(var item in seen){
                if(item.Twins==null){
                    if(!ConsiderAt(place,item,ref found))return null;
                }else{
                    foreach(var member in item.Twins)if(!ConsiderAt(place,member,ref found))return null;
                }
            }
            return SplitAt(place,found,seen)?null:found;
        }
        static RoomItem MemberAt(RoomItem group,RoomItem view){
            if(group.Twins==null)return SamePlace(group.Bounds,view.Bounds)?group:null;
            RoomItem found=null;
            foreach(var member in group.Twins){
                if(!member.VisibleExtent.HasValue||!view.VisibleExtent.HasValue)return null;
                if(!SamePlace(member.Bounds,view.Bounds))continue;
                if(found!=null)return null;
                found=member;
            }
            return SplitAt(view.Bounds,found,group.Twins)?null:found;
        }
        internal void ObserveCover(RoomItem earlier,RoomItem current,SpatialFrame frame,ObjectContinuity memory){
            if(current.Twins==null)StartMember(earlier,current,current,frame,memory);
            else foreach(var member in current.Twins)StartMember(earlier,current,member,frame,memory);
        }
        internal static RoomItem PriorMember(RoomItem earlier,RoomItem current,RoomItem member){
            var previous=MemberAt(earlier,member);
            return previous!=null&&MemberAt(current,previous)==member?previous:null;
        }
        void StartMember(RoomItem earlier,RoomItem current,RoomItem member,SpatialFrame frame,ObjectContinuity memory){
            var coverage=EyeRoom.Region(frame,member.Bounds,true);
            if(coverage!=EyeRoom.Coverage.Partial&&coverage!=EyeRoom.Coverage.Covered)return;
            var previous=PriorMember(earlier,current,member);
            if(previous!=null)Start(previous,member,frame,coverage,memory);
        }
        internal void Start(RoomItem earlier,RoomItem before,SpatialFrame frame,EyeRoom.Coverage coverage,ObjectContinuity memory){
            // Reobserving one class at the same spot is a single cover. Keep
            // competing classes until the reveal can be matched both ways.
            if(frame.At!=frameAt||lastOpen!=frameAt||(coverage!=EyeRoom.Coverage.Partial&&coverage!=EyeRoom.Coverage.Covered)||
                !Measured(earlier)||!Measured(before)||earlier.Class!=before.Class||!SamePlace(earlier.Bounds,before.Bounds)||
                earlier.UnresolvedAt(earlier.Bounds)||earlier.UnresolvedAt(before.Bounds)||
                before.UnresolvedAt(earlier.Bounds)||before.UnresolvedAt(before.Bounds)||
                traces.Any(t=>t.Before.Class==before.Class&&SamePlace(t.Before.Bounds,before.Bounds)))return;
            bool outline=HasOutline(earlier)&&HasOutline(before)&&Silhouette.Agree(earlier.Contour,before.Contour);
            bool colour=HasColour(earlier)&&HasColour(before)&&SameColour(earlier,before);
            if(!outline&&!colour)return;
            var areaHistory=memory.Areas.Find(e=>e.Kind==before.Class);
            var prior=before.AgreedExtents(earlier);
            bool trusted=false;
            double? scale=areaHistory==null||areaHistory.Scale==null?null:areaHistory.Scale.Estimate(prior,out trusted);
            var trace=new Trace{Earlier=earlier,Before=before,Started=frame.At,Width=frame.RoomWidth,Height=frame.RoomHeight,
                OutlineBefore=outline,ColourBefore=colour,
                PriorExtents=prior,AreaForecast=memory.PredictAreaChange(before.Class),
                ScaleForecast=scale,ScaleSupported=trusted,ScaleMean=scale.HasValue?areaHistory.Scale.Delta:0,
                AreaSupported=areaHistory!=null&&areaHistory.Supported,
                HueContext=outline&&colour?memory.ColourAtCover(before.Class,earlier,before):new ColourPrediction(),
                Timing=memory.TimingAtCover(before.Class),Forecast=memory.Predict(before.Class),
                OutlineForecast=memory.PredictOutline(before.Class),ColourForecast=memory.PredictColour(before.Class)};
            trace.Place=places.Start(earlier,before,trace.HueContext.Channel,frame.At);
            trace.TimedArea=areaTiming.Start(before.Class,prior,frame.At);
            if(coverage==EyeRoom.Coverage.Covered)trace.FullFrame(frame.At);
            // Staggered leading edges can give two objects different onset
            // times even when the same cover subsequently hides them both.
            foreach(var other in traces)
                if(other.Before.Class==before.Class&&other.Revealed==DateTime.MinValue)
                    other.Interrupted=trace.Interrupted=true;
            traces.Add(trace);
        }
        internal void View(SpatialFrame frame){
            if(frame==null){Clear();return;}
            if(frame.At<=frameAt)return;
            if(!frame.Current(frame.At)){Clear();return;}
            places.Grid(frame.RoomWidth,frame.RoomHeight,frame.At);
            areaTiming.Grid(frame.RoomWidth,frame.RoomHeight,frame.At);
            bool closed=frame.Eyes.Closure>.55;
            if(!CareReading.Recent(frame.At,frameAt,3)||
                (closed||frameAt!=lastOpen)&&!CareReading.Recent(frame.At,lastOpen,CameraTimeline.SightTimeout))
                traces.Clear();
            DateTime previous=frameAt;
            // A new eye pose can reuse the same room image. It measures
            // occlusion, but cannot extend the camera's continuity window.
            bool continuousCamera=CareReading.Recent(frame.CameraAt,cameraAt,CameraTimeline.SightTimeout);
            frameAt=frame.At;cameraAt=frame.CameraAt;
            if(closed){
                // A blink supplies no new evidence about the cover or a reveal.
                // Keep only a fully witnessed cover awaiting its first clear view.
                traces.RemoveAll(t=>!t.Covered||t.Revealed!=DateTime.MinValue);
                foreach(var t in traces)t.Interrupted=true;
                return;
            }
            lastOpen=frameAt;
            for(int i=traces.Count-1;i>=0;i--){
                var t=traces[i];
                var view=EyeRoom.Region(frame,t.Before.Bounds,true);
                if(!CareReading.Recent(frame.At,t.Started,12)||t.Width!=frame.RoomWidth||t.Height!=frame.RoomHeight||
                    view==EyeRoom.Coverage.Unknown){traces.RemoveAt(i);continue;}
                // Never count a missed observation or two separate stretches
                // of cover as one uninterrupted interval. A partial edge is
                // not part of the clock. Slow recognition after the first
                // clear frame cannot change the measured duration.
                if(t.Covered&&t.Revealed==DateTime.MinValue&&
                    (!continuousCamera||!CareReading.Recent(frame.At,t.LastFull,CameraTimeline.SightTimeout)||
                     view==EyeRoom.Coverage.Covered&&t.LastFull!=previous))t.Interrupted=true;
                if(view==EyeRoom.Coverage.Clear){
                    if(!t.Covered){traces.RemoveAt(i);continue;}
                    t.ClearFrame(frame,previous);
                }else if(t.Revealed!=DateTime.MinValue)traces.RemoveAt(i);
                else if(view==EyeRoom.Coverage.Covered)t.FullFrame(frame.At);
            }
        }
        internal void Sample(RoomItem[] seen,DateTime stamp,ObjectContinuity memory){
            if(lastOpen!=frameAt)return;
            List<RevealEncounter> encounters=null;
            // Test uniqueness in both directions. A single detector box
            // can span two former objects even when neither has another
            // candidate. Keep both origins for the entire sample.
            var revealed=traces.Count>1?traces.Where(t=>t.CanSample(stamp,frameAt)).ToArray():null;
            for(int i=traces.Count-1;i>=0;i--){
                var t=traces[i];
                if(t.Revealed==DateTime.MinValue||stamp<t.Revealed||stamp<=t.LastSample)continue;
                if(!t.CanSample(stamp,frameAt)){
                    traces.RemoveAt(i);continue;
                }
                var single=SingleAt(t.Before.Bounds,seen);
                if(single==null||t.FitsAlternative(single.Bounds,revealed)){
                    traces.RemoveAt(i);continue;
                }
                if(!t.CompareEarlierReturns(single,seen)){traces.RemoveAt(i);continue;}
                if(t.FirstSample==DateTime.MinValue)t.FirstSample=stamp;
                t.LastSample=stamp;t.LastLocation=single.Bounds;
                bool sized=t.ObserveExtent(single);
                // A detailed measurement can follow a class-only detection
                // in a crowded field. The latter establishes location only.
                if(!Measured(single)){
                    if(single.FieldHasUnresolvedObjects||!t.Returns.Any(p=>p.AppearanceDeferred&&p.Bounds==single.Bounds))t.Returns.Add(single);
                    continue;
                }
                var measured=t.CompareReturn(single,stamp,sized);
                t.Returns.Add(single);
                double? change=null;
                if((measured&Feature.Area)!=0){
                    change=RoomItem.MeasuredAreaChange(t.PriorExtents,t.ReturnExtents.Value);
                    // An inconclusive pair closes this member's area test.
                    // It must not consume the shared opportunity for a sibling.
                    if(!change.HasValue){t.Scored|=Feature.Area;measured&=~Feature.Area;}
                }
                if(t.Complete){traces.RemoveAt(i);continue;}
                if(measured==Feature.None)continue;
                if(encounters==null)encounters=new List<RevealEncounter>();
                var encounter=encounters.Find(e=>e.SharesViews(t));
                if(encounter==null){encounter=new RevealEncounter{Origin=t};encounters.Add(encounter);}
                encounter.Measured|=measured;
                bool? shapeMatch=t.OutlineAgreement.Unanimous,hueMatch=t.ColourAgreement.Unanimous;
                if((measured&Feature.Outline)!=0&&shapeMatch.HasValue)encounter.Outlines.Add(shapeMatch.Value);
                if((measured&Feature.Colour)!=0&&hueMatch.HasValue)encounter.Colours.Add(hueMatch.Value);
                if((measured&Feature.Joint)!=0&&shapeMatch.HasValue&&hueMatch.HasValue)
                    encounter.Joint.Add(shapeMatch.Value&&hueMatch.Value);
                if(change.HasValue)encounter.AddArea(t,change.Value);
            }
            // Read the same spatial snapshot in either iteration order, even
            // when no feature was confirmed or a sibling has just been removed.
            if(revealed!=null&&revealed.Length>1)
                foreach(var trace in traces)trace.RememberAlternatives(revealed,stamp);
            if(encounters==null)return;
            foreach(var e in encounters.OrderBy(x=>x.Origin.Started).ThenBy(x=>x.Origin.Revealed).ThenBy(x=>x.Origin.FirstSample)){
                e.Score(memory);
                // A shared view has a single opportunity per channel. A later
                // clear measurement can still resolve the missing channels.
                foreach(var trace in traces)if(e.SharesViews(trace))trace.Scored|=e.Measured;
            }
            traces.RemoveAll(t=>t.Complete);
        }
    }
}
