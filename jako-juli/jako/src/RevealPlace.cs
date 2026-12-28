using System;
using System.Collections.Generic;

namespace Tunek
{
    // Positions refer to this camera series only. No detector boxes, pixels
    // or location traces enter the saved object or word memories.
    internal sealed class RevealPlace
    {
        // The outline comparison uses one bit per retained return.
        const int HistoryLimit=48;
        internal struct Evidence
        {
            internal double Gain;
            internal int Direction;
        }
        internal struct Return
        {
            internal DateTime At;
            internal double X,Y,Width,Height,Clock;
            internal System.Windows.Rect Extents,Site;
            internal double[] Shape;
            internal double Radius;
            internal Evidence ByPlace,BySize,ByOutline;
            internal DateTime ComparedWith;
            internal bool Match,Boundary;
            // Both pre-cover measurements lie in the ball about the pooled
            // outline. Distinct groups must not share even an intermediate
            // outline that would be accepted as either one.
            internal int Relation(Return other){
                double gap=Math.Sqrt(Silhouette.DistanceSquared(Shape,other.Shape));
                double spread=Radius+other.Radius;
                if(gap+spread<=Silhouette.Tolerance)return 1;
                return gap-spread>2*Silhouette.Tolerance?-1:0;
            }
            internal double DistanceSquared(Return other){
                if(Math.Abs(Width-other.Width)>.35*Math.Min(Width,other.Width)||
                    Math.Abs(Height-other.Height)>.35*Math.Min(Height,other.Height))return double.NaN;
                return SeparationSquared(other);
            }
            internal double SeparationSquared(Return other){
                double dx=2*(X-other.X)/(Width+other.Width),dy=2*(Y-other.Y)/(Height+other.Height);
                return dx*dx+dy*dy;
            }
            internal bool DifferentSize(Return other){
                var a=Extents;var b=other.Extents;
                // Both dimensions must change in the same direction. Only
                // compare sizes if their possible aspect ratios overlap.
                return (a.Right<b.Left&&a.Bottom<b.Top||b.Right<a.Left&&b.Bottom<a.Top)&&
                    a.Left*b.Top<=b.Right*a.Bottom&&b.Left*a.Top<=a.Right*b.Bottom;
            }
            internal bool SameCentre(Return other){
                // A large silhouette cannot enlarge the neighbourhood of
                // a small one. Use the smaller view for both axes.
                double dx=(X-other.X)/Math.Min(Width,other.Width);
                double dy=(Y-other.Y)/Math.Min(Height,other.Height);
                return dx*dx+dy*dy<=.25;
            }
        }
        sealed class Group
        {
            internal int Count,Hits;
            internal double Time,TimeSquares,HitTime;
            double min=1,max,surprise;
            // Temporary, bounded by the same 48 returns as the trial.
            // A group with a single duration needs no extra storage.
            double[] clocks;
            PairedForecastScore higher=new PairedForecastScore(),lower=new PairedForecastScore();
            internal double Surprise(bool match){
                if(Count<6)return 0;
                double probability=match?Mean:1-Mean;
                return Math.Max(0,.9*surprise+Math.Min(1,Math.Log(.5/probability)));
            }
            internal void Add(Return item,bool local,bool bySize){
                Add(item,local,bySize?item.BySize:item.ByPlace);
            }
            internal void Add(Return item,bool local,Evidence test){
                // Keep a witnessed local break even when the oldest samples
                // expire. An unrelated region cannot reset all distant sites.
                surprise=Surprise(item.Match);
                if(local&&item.Boundary||surprise>2){
                    Count=Hits=0;min=1;max=surprise=0;clocks=null;
                    Time=TimeSquares=HitTime=0;
                    higher=new PairedForecastScore();lower=new PairedForecastScore();
                    // This outcome ended the old run. Its prediction
                    // cannot validate the new relationship.
                    test=new Evidence();
                }
                if(clocks==null&&Count>0&&item.Clock!=min){
                    clocks=new double[HistoryLimit];
                    for(int i=0;i<Count;i++)clocks[i]=min;
                }
                if(clocks!=null)clocks[Count]=item.Clock;
                Count++;
                Time+=item.Clock;TimeSquares+=item.Clock*item.Clock;
                if(item.Match){Hits++;HitTime+=item.Clock;}
                min=Math.Min(min,item.Clock);max=Math.Max(max,item.Clock);
                higher.Record(test.Direction>0?(double?)test.Gain:null);
                lower.Record(test.Direction<0?(double?)test.Gain:null);
            }
            internal bool Covers(double x){return Count>=4&&min<=x&&x<=max;}
            double ClockAt(int index){return clocks==null?min:clocks[index];}
            internal double DurationImbalance(Group other){
                if(clocks==null&&other.clocks==null)return min==other.min?0:1;
                if(clocks!=null)Array.Sort(clocks,0,Count);
                if(other.clocks!=null)Array.Sort(other.clocks,0,other.Count);
                int a=0,b=0,low=0,high=0,total=Count*other.Count;
                // Largest difference in proportions over any time interval.
                // Pool ties and use the same integer denominator for both sides.
                while(a<Count||b<other.Count){
                    double t=b==other.Count||a<Count&&ClockAt(a)<other.ClockAt(b)?
                        ClockAt(a):other.ClockAt(b);
                    while(a<Count&&ClockAt(a)<=t)a++;
                    while(b<other.Count&&other.ClockAt(b)<=t)b++;
                    int d=a*other.Count-b*Count;
                    low=Math.Min(low,d);high=Math.Max(high,d);
                }
                // Alternating bands can hide from a single interval. Match
                // as much of each distribution as possible in time order.
                // Never reuse a matched share. The tolerance is one time
                // scale from the timing curve (sqrt of its .0004 ridge).
                const double tolerance=.02+1e-12; // Include equality after subtraction.
                int left=other.Count,right=Count,paired=0;
                a=b=0;
                while(a<Count&&b<other.Count){
                    double gap=ClockAt(a)-other.ClockAt(b);
                    if(gap < -tolerance)left=0;
                    else if(gap > tolerance)right=0;
                    else{
                        int take=Math.Min(left,right);
                        paired+=take;left-=take;right-=take;
                    }
                    if(left==0){a++;left=other.Count;}
                    if(right==0){b++;right=Count;}
                }
                return (double)Math.Max(high-low,total-paired)/total;
            }
            internal PairedForecastScore Test(int direction){return direction>0?higher:lower;}
            internal double Mean {get{return (1.0+Hits)/(2+Count);}}
            internal double Uncertainty {get{return Mean*(1-Mean)/(Count+3);}}
        }
        struct Comparison
        {
            internal double Local,Pooled;
            internal double? Sequence;
            internal int Direction;
            internal bool Supported,CanPool,Repeated;
            internal Evidence Score(bool match,double general,double? existing){
                if(Direction==0)return new Evidence();
                double y=match?1:0;
                double a=y-general,b=y-existing.GetValueOrDefault(general),c=y-Pooled,d=y-Local;
                double loss=Math.Min(a*a,Math.Min(b*b,c*c));
                if(Sequence.HasValue){
                    double e=y-Sequence.Value;
                    loss=Math.Min(loss,e*e);
                }
                return new Evidence{Direction=Direction,Gain=loss-d*d};
            }
        }
        internal sealed class Trial
        {
            struct OutlineSample
            {
                internal Return Item;
                internal int Side;
            }
            readonly Return origin;
            readonly List<Return> same=new List<Return>(),elsewhere=new List<Return>(),resized=new List<Return>();
            readonly List<Return> history,projection=new List<Return>();
            readonly List<OutlineSample> outlines=new List<OutlineSample>();
            readonly ulong[] conflicts;
            internal Trial(Return start,List<Return> records){
                origin=start;
                history=records;
                int alternatives=0;
                // Freeze the alternatives before the cover ends. A different
                // site AND a different size isolate neither cue.
                foreach(var item in records){
                    if(origin.Site.IntersectsWith(item.Site)&&origin.Extents.IntersectsWith(item.Extents)){
                        int side=origin.Relation(item);
                        outlines.Add(new OutlineSample{Item=item,Side=side});
                        if(side<0)alternatives++;
                    }
                    if(!Silhouette.Agree(item.Shape,origin.Shape))continue;
                    if(origin.Extents.IntersectsWith(item.Extents)){
                        double distance=origin.DistanceSquared(item);
                        if(distance<=.25)same.Add(item);
                        else if(distance>=1)elsewhere.Add(item);
                    }else if(origin.DifferentSize(item)){
                        if(origin.SameCentre(item))resized.Add(item);
                    }else continue;
                    projection.Add(item);
                }
                if(alternatives<4||outlines.Count-alternatives<4)return;
                // Pairwise outline distances are frozen at cover onset. A
                // panel read only needs to pick the appropriate time window.
                conflicts=new ulong[outlines.Count];
                for(int i=1;i<outlines.Count;i++){
                    var member=outlines[i];
                    for(int j=0;j<i;j++){
                        var earlier=outlines[j];
                        if(earlier.Item.Relation(member.Item)!=earlier.Side*member.Side)conflicts[i]|=1UL<<j;
                    }
                }
            }
            Comparison CompareOutlines(double clock,out DateTime comparedWith){
                comparedWith=DateTime.MinValue;
                if(conflicts==null)return new Comparison();
                var site=origin.Site;var size=origin.Extents;
                var near=new Group();var other=new Group();
                int lastSide=0,count=0,switches=0;bool previous=false;
                ulong included=0;
                DateTime last=DateTime.MinValue;
                for(int i=0;i<outlines.Count;i++){
                    var member=outlines[i];var item=member.Item;
                    if(Math.Abs(item.Clock-clock)>.12)continue;
                    // A chain of compatible measurements is insufficient.
                    // Require one shared footprint and exactly two mutually
                    // distinguishable sets within this duration range.
                    site=System.Windows.Rect.Intersect(site,item.Site);
                    size=System.Windows.Rect.Intersect(size,item.Extents);
                    if(member.Side==0||site.IsEmpty||size.IsEmpty||(included&conflicts[i])!=0)return new Comparison();
                    included|=1UL<<i;
                    // Only a switch of outline tests the contrast. If its
                    // actual rival has left this set, retire that gain too.
                    bool paired=lastSide==-member.Side&&item.ComparedWith==last;
                    var group=member.Side==1?near:other;
                    group.Add(item,true,paired?item.ByOutline:new Evidence());
                    if(count>0&&previous!=item.Match)switches++;
                    count++;
                    previous=item.Match;
                    lastSide=member.Side;last=item.At;
                }
                if(lastSide<0)comparedWith=last;
                var comparison=Separate(clock,near,other);
                if(comparison.Direction==0)return comparison;
                // A regular alternation can predict the next outcome even
                // without observing a contour. Score against it before the
                // return, using all transitions, including repeated shapes.
                double flip=(1.0+switches)/(count+1);
                comparison.Sequence=previous?1-flip:flip;
                return comparison;
            }
            Comparison Compare(double clock,bool bySize,out Group near){
                near=new Group();var far=new Group();
                foreach(var item in same)if(Math.Abs(item.Clock-clock)<=.12)near.Add(item,true,bySize);
                foreach(var item in bySize?resized:elsewhere)
                    if(Math.Abs(item.Clock-clock)<=.12)far.Add(item,false,bySize);
                return Separate(clock,near,far);
            }
            static Comparison Separate(double clock,Group near,Group far){
                // Require observed durations on both sides at both locations.
                // A position visited only for shorter covers is confounded.
                if(!near.Covers(clock)||!far.Covers(clock))return new Comparison();
                double delta=near.Mean-far.Mean;
                // Overlapping ranges need not have the same distribution.
                // Discount the difference a common duration trend explains.
                int n=near.Count+far.Count;
                double mean=(double)(near.Hits+far.Hits)/n,time=near.Time+far.Time;
                double spread=near.TimeSquares+far.TimeSquares-time*time/n;
                double slope=spread>1e-10?(near.HitTime+far.HitTime-mean*time)/spread:0;
                int sign=Math.Sign(delta);
                double explained=slope*(near.Time/near.Count-far.Time/far.Count);
                double remaining=Math.Abs(delta)-2*Math.Sqrt(near.Uncertainty+far.Uncertainty);
                // Place, size and outline face the same timing alternatives.
                // These bounds explain the same difference, so do not add them.
                if(remaining<=Math.Max(0,sign*explained)||remaining<=near.DurationImbalance(far))
                    return new Comparison();
                var a=near.Test(sign);var b=far.Test(-sign);
                bool repeated=a.Useful&&b.Useful;
                return new Comparison{
                    Direction=sign,Local=near.Mean,Pooled=mean,
                    Supported=a.Checks>=4&&b.Checks>=4&&repeated,Repeated=repeated,
                    CanPool=a.Advantage>0&&b.Advantage>0};
            }
            // Share support for a direction only after the current size
            // has itself beaten its rivals on both sides. Every contributing
            // gain was earned within its own size, never across sizes.
            bool AcrossSizes(double clock,int sign){
                var near=new Group();var far=new Group();
                foreach(var item in projection){
                    if(Math.Abs(item.Clock-clock)>.12)continue;
                    double distance=origin.DistanceSquared(item);
                    if(distance<=.25)near.Add(item,true,false);
                    else if(distance>=1)far.Add(item,false,false);
                }
                var cross=Separate(clock,near,far);
                return cross.Direction==sign&&cross.Supported;
            }
            // Ask whether the same two size ranges have independently
            // predicted a difference at one other site. Never compare a
            // small item at one site directly to a large one at another.
            bool AcrossSites(double clock,int sign){
                var matching=origin.Extents;
                var alternate=System.Windows.Rect.Empty;
                var first=new Group();var second=new Group();
                for(int i=0;i<projection.Count;i++){
                    var item=projection[i];
                    if(Math.Abs(item.Clock-clock)>.12)continue;
                    bool similar=origin.Extents.IntersectsWith(item.Extents);
                    if(similar){
                        matching=System.Windows.Rect.Intersect(matching,item.Extents);
                        if(matching.IsEmpty)return false;
                    }else{
                        alternate=alternate.IsEmpty?item.Extents:System.Windows.Rect.Intersect(alternate,item.Extents);
                        if(alternate.IsEmpty)return false;
                    }
                    bool local=origin.SameCentre(item);
                    if(!local&&origin.SeparationSquared(item)<1)return false;
                    // A chain of overlapping positions does not establish
                    // a single site. Check every pair within the frozen,
                    // bounded history, including both size classes.
                    for(int j=0;j<i;j++){
                        var prior=projection[j];
                        if(Math.Abs(prior.Clock-clock)>.12)continue;
                        if(local==origin.SameCentre(prior)){
                            if(!item.SameCentre(prior))return false;
                        }else if(item.SeparationSquared(prior)<1)return false;
                        if(similar!=origin.Extents.IntersectsWith(prior.Extents)&&!item.DifferentSize(prior))return false;
                    }
                    if(local)continue;
                    var group=similar?first:second;
                    group.Add(item,true,true);
                }
                var other=Separate(clock,first,second);
                return other.Direction==sign&&other.Supported;
            }
            double? Geometry(double clock){
                if(same.Count<4||elsewhere.Count<4&&resized.Count<4)return null;
                Group near;
                // Both comparisons predict the same local sample. They
                // earn support separately and never add two observations.
                var p=Compare(clock,false,out near);
                if(!p.Supported&&p.CanPool&&resized.Count>0&&AcrossSizes(clock,p.Direction))return p.Local;
                if(!p.Supported&&resized.Count>=4){
                    p=Compare(clock,true,out near);
                    // Both sizes must already have improved predictions
                    // repeatedly here. Only the local rate is returned.
                    if(!p.Supported&&p.Repeated&&elsewhere.Count>=4&&AcrossSites(clock,p.Direction))return p.Local;
                }
                return p.Supported?(double?)p.Local:null;
            }
            internal double? Estimate(double clock){
                double? established=Geometry(clock);
                if(established.HasValue||conflicts==null)return established;
                DateTime previous;
                var outline=CompareOutlines(clock,out previous);
                return outline.Supported?(double?)outline.Local:null;
            }
            internal void Finish(double clock,bool match,double general,double? existing){
                if(!(clock>0&&clock<=1)||history.Count>0&&history[history.Count-1].At>=origin.At)return;
                // Test the candidate from cover onset even before it qualifies
                // for use. A correct guess from the base rate earns no gain.
                Group near;
                var place=Compare(clock,false,out near);
                var result=origin;result.Clock=clock;result.Match=match;
                result.Boundary=near.Surprise(match)>2;
                if(!result.Boundary){
                    result.ByPlace=place.Score(match,general,existing);
                    if(resized.Count>=4)
                        result.BySize=Compare(clock,true,out near).Score(match,general,existing);
                    if(conflicts!=null&&!Geometry(clock).HasValue){
                        DateTime previous;
                        var outline=CompareOutlines(clock,out previous);
                        if(previous!=DateTime.MinValue&&outline.Direction!=0){
                            result.ByOutline=outline.Score(match,general,existing);
                            result.ComparedWith=previous;
                        }
                    }
                }
                if(history.Count>=HistoryLimit)history.RemoveAt(0);
                history.Add(result);
            }
        }
        readonly Dictionary<int,List<Return>> records=new Dictionary<int,List<Return>>();
        int width,height;
        DateTime swept;
        internal void Clear(){records.Clear();swept=DateTime.MinValue;}
        internal void Grid(int w,int h,DateTime at){
            if(width!=w||height!=h)Clear();
            width=w;height=h;
            if(CareReading.Recent(at,swept,60))return;
            swept=at;
            foreach(var history in records.Values)history.RemoveAll(s=>!CareReading.Recent(at,s.At,1800));
        }
        static Return Centre(RoomItem item,DateTime at){
            var r=item.Bounds;
            return new Return{At=at,X=r.Left+.5*r.Width,Y=r.Top+.5*r.Height,Width=r.Width,Height=r.Height};
        }
        static System.Windows.Rect Dimensions(RoomItem item){
            var r=item.Bounds;
            // Same one-pixel uncertainty as RoomItem.ExtentRange, here
            // directly on the camera grid, which is reset on resize.
            return r.Width>0&&r.Height>0?new System.Windows.Rect(r.Width-1,r.Height-1,2,2):System.Windows.Rect.Empty;
        }
        internal Trial Start(RoomItem earlier,RoomItem before,int channel,DateTime at){
            if(channel==0||before.Clipped||earlier.Clipped||
                before.Contour==null||earlier.Contour==null||
                before.Contour.Length!=Silhouette.Width||earlier.Contour.Length!=Silhouette.Width||
                !Silhouette.Agree(earlier.Contour,before.Contour))return null;
            var point=Centre(before,at);
            var prior=Centre(earlier,at);
            if(!(point.DistanceSquared(prior)<=.0225))return null;
            point.Extents=System.Windows.Rect.Intersect(Dimensions(earlier),Dimensions(before));
            if(point.Extents.IsEmpty)return null;
            // As for the two dimensions, allow one camera pixel of
            // uncertainty per coordinate for the same-site comparison.
            point.Site=System.Windows.Rect.Intersect(new System.Windows.Rect(prior.X-1,prior.Y-1,2,2),
                new System.Windows.Rect(point.X-1,point.Y-1,2,2));
            // A site may always contain one particular shape. Compare like
            // outlines at different sites, retaining only six pooled values.
            point.Shape=new double[Silhouette.Width];
            for(int i=0;i<point.Shape.Length;i++)point.Shape[i]=.5*(earlier.Contour[i]+before.Contour[i]);
            point.Radius=.5*Math.Sqrt(Silhouette.DistanceSquared(earlier.Contour,before.Contour));
            int key=before.Class*(2*Appearance.Hues+1)+channel;
            List<Return> history;
            if(!records.TryGetValue(key,out history))records[key]=history=new List<Return>();
            history.RemoveAll(s=>!CareReading.Recent(at,s.At,1800));
            return new Trial(point,history);
        }
    }
}
