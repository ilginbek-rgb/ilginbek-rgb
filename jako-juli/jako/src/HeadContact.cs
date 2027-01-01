using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Two convex envelopes of the posed mesh, in physical desktop pixels.
    // The eight axes bound each region by sixteen support planes. Every
    // triangle belongs to at least one envelope, including the bill seam.
    internal sealed class HeadContour
    {
        static readonly Vector[] axes=Normals();
        const double TouchTolerance=1e-7;
        static Vector[] Normals(){
            var result=new Vector[8];
            for(int i=0;i<result.Length;i++){
                double a=i*Math.PI/result.Length;
                result[i]=i==4?new Vector(0,1):new Vector(Math.Cos(a),Math.Sin(a));
            }
            return result;
        }
        const double BillBase=.625,BillTop=1.105,BillHalfWidth=.135;
        internal static bool Bill(Point3D p){return p.Z>BillBase&&p.Y<BillTop&&Math.Abs(p.X)<BillHalfWidth;}
        internal static int TouchSurfaces(Point3D a,Point3D b,Point3D c){
            if(Bill(a)&&Bill(b)&&Bill(c))return 2;
            if(a.Z<=BillBase&&b.Z<=BillBase&&c.Z<=BillBase||a.Y>=BillTop&&b.Y>=BillTop&&c.Y>=BillTop||
               a.X<=-BillHalfWidth&&b.X<=-BillHalfWidth&&c.X<=-BillHalfWidth||a.X>=BillHalfWidth&&b.X>=BillHalfWidth&&c.X>=BillHalfWidth)return 1;
            // Keep boundary triangles on both sides. A point inside the
            // bill can be interpolated even when all vertices lie outside.
            return 3;
        }
        internal static byte[] Groups(MeshGeometry3D mesh){
            var groups=new byte[mesh.Positions.Count];var indices=mesh.TriangleIndices;
            for(int i=0;i<indices.Count;i+=3){
                int a=indices[i],b=indices[i+1],c=indices[i+2];
                byte group=Bill(mesh.Positions[a])&&Bill(mesh.Positions[b])&&Bill(mesh.Positions[c])?(byte)2:(byte)1;
                groups[a]|=group;groups[b]|=group;groups[c]|=group;
            }
            return groups;
        }
        internal sealed class Envelope
        {
            readonly double[] low=new double[axes.Length],high=new double[axes.Length];
            internal Rect Bounds=Rect.Empty;
            internal void Add(Point p){
                bool first=Bounds.IsEmpty;Bounds.Union(p);
                for(int i=0;i<axes.Length;i++){
                    double value=p.X*axes[i].X+p.Y*axes[i].Y;
                    if(first||value<low[i])low[i]=value;
                    if(first||value>high[i])high[i]=value;
                }
            }
            // The open interval of translations along one axis for which
            // the two projected intervals overlap. Its endpoints just touch.
            internal void Slab(Rect box,double x,double y,int i,out double from,out double to){
                var n=axes[i];double centre=x*n.X+y*n.Y;
                double radius=.5*(box.Width*Math.Abs(n.X)+box.Height*Math.Abs(n.Y));
                from=centre-radius-high[i];to=centre+radius-low[i];
            }
            internal Vector Separate(Rect box,Vector shift){
                if(Bounds.IsEmpty||box.IsEmpty)return new Vector();
                double x=box.X+.5*box.Width-shift.X,y=box.Y+.5*box.Height-shift.Y;
                double best=Double.PositiveInfinity;var push=new Vector();
                for(int i=0;i<axes.Length;i++){
                    double from,to;Slab(box,x,y,i,out from,out to);
                    if(from>=-TouchTolerance||to<=TouchTolerance)return new Vector();
                    if(-from<best){best=-from;push=from*axes[i];}
                    if(to<best){best=to;push=to*axes[i];}
                }
                return push;
            }
            // Same open slabs and contact tolerance as Separate. All eight
            // axes must overlap at the same fraction of this translation.
            internal bool Sweeps(Rect box,Vector start,Vector end){
                if(Bounds.IsEmpty||box.IsEmpty||!(box.Width>0&&box.Height>0))return false;
                double x=box.X+.5*box.Width-start.X,y=box.Y+.5*box.Height-start.Y;
                double enter=0,exit=1;
                for(int i=0;i<axes.Length;i++){
                    double lowEdge,highEdge;
                    Slab(box,x,y,i,out lowEdge,out highEdge);
                    double delta=Vector.Multiply(end-start,axes[i]);
                    if(!NeighbourHabitat.OverTime(-lowEdge-TouchTolerance,delta-lowEdge-TouchTolerance,ref enter,ref exit)||
                       !NeighbourHabitat.OverTime(highEdge-TouchTolerance,highEdge-delta-TouchTolerance,ref enter,ref exit))return false;
                }
                return true;
            }
        }

        // For a single convex contact, the shortest translation to a free
        // boundary is the least signed depth over the unit face normals.
        // Along one straight segment these depths are affine. Their minimum
        // peaks at an endpoint or where two faces exchange order.
        internal sealed class Clearance
        {
            readonly double[] depth=new double[2*axes.Length],rate=new double[2*axes.Length];
            double At(double t){
                double nearest=double.PositiveInfinity;
                for(int i=0;i<depth.Length;i++){
                    nearest=Math.Min(nearest,depth[i]+t*rate[i]);
                    if(nearest<=0)return 0;
                }
                return nearest;
            }
            internal double Peak(Envelope region,Rect box,Vector start,Vector end){
                if(!region.Sweeps(box,start,end))return 0;
                double x=box.X+.5*box.Width-start.X,y=box.Y+.5*box.Height-start.Y;
                for(int i=0;i<axes.Length;i++){
                    double lo,hi;
                    region.Slab(box,x,y,i,out lo,out hi);
                    depth[2*i]=-lo-TouchTolerance;
                    depth[2*i+1]=hi-TouchTolerance;
                    rate[2*i]=Vector.Multiply(end-start,axes[i]);
                    rate[2*i+1]=-rate[2*i];
                }
                double peak=Math.Max(At(0),At(1));
                for(int i=0;i<depth.Length;i++)for(int j=0;j<i;j++){
                    double slope=rate[i]-rate[j];
                    if(slope==0)continue;
                    double t=(depth[j]-depth[i])/slope;
                    if(t>0&&t<1&&depth[i]+t*rate[i]>peak)peak=Math.Max(peak,At(t));
                }
                return peak;
            }
            // These are lower bounds from the original, unloaded mesh.
            // Moving away from one region could move the other into a box.
            internal double Required(HeadContour head,Rect box,Vector start,Vector end){
                return Math.Max(Peak(head.Beak,box,start,end),Peak(head.Crown,box,start,end));
            }
        }

        // A strip and a head region exclude a convex polygon of translations.
        // The nearest free translation lies on a boundary of their union.
        // Pushing off one strip at a time treats internal seams as surfaces.
        internal sealed class ContactSpace
        {
            const double Epsilon=1e-9;
            sealed class Block
            {
                internal readonly double[] Low=new double[axes.Length],High=new double[axes.Length];
                internal bool Set(Envelope region,Rect box,Vector grip,double radius){
                    double x=box.X+.5*box.Width-grip.X,y=box.Y+.5*box.Height-grip.Y;
                    for(int i=0;i<axes.Length;i++){
                        region.Slab(box,x,y,i,out Low[i],out High[i]);
                        if(Low[i]>=radius||High[i]<=-radius)return false;
                    }
                    return true;
                }
                // Intersect this polygon with p + t * tangent. A coincident
                // boundary is free, even when two strips share that boundary.
                internal bool Cut(int axis,Vector p,Vector tangent,out Interval cut){
                    cut=new Interval{Low=double.NegativeInfinity,High=double.PositiveInfinity};
                    for(int i=0;i<axes.Length;i++){
                        if(i==axis)continue;
                        double centre=axes[i]*p,slope=axes[i]*tangent;
                        double a=(Low[i]-centre)/slope,b=(High[i]-centre)/slope;
                        cut.Low=Math.Max(cut.Low,Math.Min(a,b));cut.High=Math.Min(cut.High,Math.Max(a,b));
                        if(cut.Low>=cut.High-Epsilon)return false;
                    }
                    return true;
                }
            }
            struct Interval:IComparable<Interval>
            {
                internal double Low,High;
                public int CompareTo(Interval other){return Low.CompareTo(other.Low);}
            }
            readonly List<Block> blocks=new List<Block>();
            readonly List<Interval> cuts=new List<Interval>();
            int count;
            Vector preferred,best;
            double cost;
            void Add(Envelope region,Rect box,Vector grip,double radius){
                if(box.IsEmpty)return;
                if(count==blocks.Count)blocks.Add(new Block());
                if(blocks[count].Set(region,box,grip,radius))count++;
            }
            void Offer(Vector candidate){
                double d=(candidate-preferred).LengthSquared;
                if(d>cost+Epsilon)return;
                if(Math.Abs(d-cost)<=Epsilon){
                    // Resolve exact ties by strain and then coordinates,
                    // independent of the order of the peer's triangles.
                    double extra=candidate.LengthSquared-best.LengthSquared;
                    if(extra>Epsilon||Math.Abs(extra)<=Epsilon&&
                        (candidate.X>best.X||candidate.X==best.X&&candidate.Y>=best.Y))return;
                }
                cost=d;best=candidate;
            }
            void Boundary(int owner,int axis,double offset,double radius){
                if(Math.Abs(offset)>radius+Epsilon)return;
                var normal=axes[axis];double distance=offset-normal*preferred;
                if(distance*distance>cost+Epsilon)return;
                var p=offset*normal;var tangent=new Vector(-normal.Y,normal.X);
                double edge=Math.Sqrt(Math.Max(0,radius*radius-offset*offset));
                double target=tangent*preferred;
                Interval face;
                if(!blocks[owner].Cut(axis,p,tangent,out face))return;
                double start=Math.Max(-edge,face.Low),end=Math.Min(edge,face.High);
                if(start>end+Epsilon)return;
                double closest=Math.Max(start,Math.Min(target,end));
                if(distance*distance+(target-closest)*(target-closest)>cost+Epsilon)return;
                cuts.Clear();
                // Neighbouring strips often bury a whole face. Check those
                // first, especially when the trunk must resolve a deep load.
                for(int step=1;step<count;step++){
                    int i=owner+((step&1)==0?-(step/2):(step+1)/2);
                    if(i<0)i+=count;else if(i>=count)i-=count;
                    var block=blocks[i];
                    if(offset<=block.Low[axis]+Epsilon||offset>=block.High[axis]-Epsilon)continue;
                    Interval cut;
                    if(!block.Cut(axis,p,tangent,out cut)||cut.High<start||cut.Low>end)continue;
                    if(cut.Low<start-Epsilon&&cut.High>end+Epsilon)return;
                    cuts.Add(cut);
                }
                // Subtract open intervals. The closest point in each free
                // interval is the projection of the relaxed neck onto it.
                cuts.Sort();
                foreach(var cut in cuts){
                    if(cut.Low>=start-Epsilon){
                        Offer(p+tangent*Math.Max(start,Math.Min(target,cut.Low)));
                        if(target<=cut.Low)return;
                    }
                    start=Math.Max(start,cut.High);
                    if(start>end+Epsilon)return;
                }
                Offer(p+tangent*Math.Max(start,Math.Min(target,end)));
            }
            bool Project(HeadContour shape,Vector grip,double radius){
                count=0;cost=double.PositiveInfinity;best=preferred;
                foreach(var box in shape.Surfaces){
                    Add(shape.Beak,box,grip,radius);Add(shape.Crown,box,grip,radius);
                }
                for(int i=0;i<count;i++)for(int k=0;k<axes.Length;k++){
                    Boundary(i,k,blocks[i].Low[k],radius);Boundary(i,k,blocks[i].High[k],radius);
                }
                return !double.IsInfinity(cost);
            }
            internal Vector Fit(HeadContour shape,Vector grip,Vector relaxed,double limit){
                if(!(limit>0))return new Vector();
                preferred=relaxed.Length>limit?relaxed*(limit/relaxed.Length):relaxed;
                foreach(var box in shape.Surfaces){
                    if(shape.Beak.Separate(box,grip+preferred).LengthSquared==0&&
                        shape.Crown.Separate(box,grip+preferred).LengthSquared==0)continue;
                    // If the neck alone cannot resolve contact, use the
                    // nearest exit direction and leave the rest to the body.
                    if(!Project(shape,grip,limit)&&!Project(shape,grip,double.PositiveInfinity))return preferred;
                    return best.Length>limit?best*(limit/best.Length):best;
                }
                return preferred;
            }
        }
        internal readonly Envelope Crown=new Envelope(),Beak=new Envelope();
        readonly Point origin;
        readonly double scale;
        internal readonly NeighbourHabitat Peer;
        internal Vector Yield;
        readonly IEnumerable<Rect> Surfaces;
        internal HeadContour(NeighbourHabitat peer,Point origin,double scale,IEnumerable<Rect> surfaces=null){
            Peer=peer;this.origin=origin;this.scale=scale;
            Surfaces=surfaces??peer.OccupiedBody;
        }
        internal void Add(Point p,byte group){
            var pixel=origin+scale*(Vector)p;
            if((group&1)!=0)Crown.Add(pixel);
            if((group&2)!=0)Beak.Add(pixel);
        }
        internal bool Intersects(Rect solid,Vector shift){
            if(!Peer.IsBodyPart(solid)||Crown.Bounds.IsEmpty||Beak.Bounds.IsEmpty)return true;
            return Crown.Separate(solid,shift+Yield).LengthSquared>0||Beak.Separate(solid,shift+Yield).LengthSquared>0;
        }
    }

    // The projected head reaches beyond the folded silhouette as the
    // shoulders pitch. Only the part of a side load that the neck can
    // absorb towards the body is local. The full swept body solver still
    // sees the resulting mesh, including any unresolved penetration.
    internal sealed class FlightNeck
    {
        double last=double.NaN,strain,relaxed,priorStrain,interval,releaseAge,nextAge;
        Rect from,fromPixel;
        internal void Clear(){
            last=double.NaN;strain=relaxed=priorStrain=interval=releaseAge=nextAge=0;
            from=fromPixel=Rect.Empty;
        }

        // Start unloading at rest instead of jumping to the maximum
        // recoil speed in the first free frame. Join the exponential decay
        // after two time constants with matching value, speed and acceleration.
        static double Remaining(double elapsed){
            double t=.5*elapsed/NeckContact.ReleaseTime;
            if(t>=1)return Math.Exp(-2*t);
            double end=Math.Exp(-2);
            return 1+t*t*t*(20*end-10+t*(15-33*end+t*(14*end-6)));
        }

        // For a proposed horizontal correction d, the right edge at t is
        // lerp(start.Right, end.Right+d, t). If it started to the left of
        // the obstacle, the tightest bound on d occurs at the last instant
        // of vertical overlap. The other side is symmetric. This keeps the
        // moving corner constrained even when the end has cleared its top.
        struct SideClearance
        {
            internal double Low,High,First;
            bool left,right;
            void Contact(double gap,double penetration,double entry,bool fromLeft){
                // Only an exposed side can initiate compression. A vertical
                // impact can precede an internal seam of a tiled obstacle.
                double side=gap/(gap+penetration);
                double first=Math.Max(side,entry);
                if(first>First)return;
                if(first<First){First=first;left=right=false;}
                if(side<entry)return;
                if(fromLeft)right=true;else left=true;
            }
            internal void Bound(Rect start,Rect end,Rect box){
                bool fromLeft=start.Right<=box.Left,fromRight=start.Left>=box.Right;
                if((!fromLeft&&!fromRight)||(fromLeft&&end.Left>=box.Right)||(fromRight&&end.Right<=box.Left)){
                    // Already over a face, or fully past the opposite side.
                    // Such a crossing stays with the rigid solver.
                    double time;
                    if(NeighbourHabitat.ContactTime(start,end,box,out time)&&time<First){
                        First=time;left=right=false;
                    }
                    return;
                }
                double entry=0,ratio=0; // entry and (1-t)/t at exit
                if(start.Bottom<=box.Top){
                    if(end.Bottom<=box.Top)return;
                    entry=(box.Top-start.Bottom)/(end.Bottom-start.Bottom);
                }else if(start.Top>=box.Bottom){
                    if(end.Top>=box.Bottom)return;
                    entry=(start.Top-box.Bottom)/(start.Top-end.Top);
                }
                if(end.Bottom<=box.Top)ratio=(box.Top-end.Bottom)/(start.Bottom-box.Top);
                else if(end.Top>=box.Bottom)ratio=(end.Top-box.Bottom)/(box.Bottom-start.Top);

                // Retain every exit bound, including the continuation of
                // the same wall in the next strip.
                if(fromLeft){
                    double bound=box.Left-end.Right+ratio*(box.Left-start.Right);
                    High=Math.Min(High,bound);
                    if(bound<0)Contact(box.Left-start.Right,end.Right-box.Left,entry,true);
                }else{
                    double bound=box.Right-end.Left-ratio*(start.Left-box.Right);
                    Low=Math.Max(Low,bound);
                    if(bound>0)Contact(start.Left-box.Right,box.Right-end.Left,entry,false);
                }
            }
            internal SideClearance WithPixels(SideClearance pixel){
                // Both projections are hard limits. Only the earliest
                // exposed side can initiate a load, including an exact tie.
                var result=First<=pixel.First?this:pixel;
                if(First==pixel.First){result.left|=pixel.left;result.right|=pixel.right;}
                result.Low=Math.Max(Low,pixel.Low);
                result.High=Math.Min(High,pixel.High);
                return result;
            }
            internal double Fit(double shift,double epsilon){
                double low=left?Low:Math.Min(0,Low),high=right?High:Math.Max(0,High);
                // Keep touching faces on the free side after the inverse 3D
                // transform. A squeezed slot with no solution needs the trunk.
                if(low>high)return 0;
                if(shift>high)return Math.Max(low,high-epsilon);
                if(shift<low)return Math.Min(high,low+epsilon);
                return shift;
            }
            // A loaded edge can still be closing as it slides past a corner.
            // Recover the free motion by undoing the previous compression.
            // Otherwise a stationary head would supply its own inward speed.
            internal double Damped(SideClearance physical,double shift,double limit,double priorShift,double dt,
                                   Rect start,Rect free,double epsilon){
                if(!(dt>0&&limit>0&&Low<=High))return shift;
                bool onRight=right&&High<0;
                if(!onRight&&!(left&&Low>0))return shift;
                // The raster can require a harder stop, but crossing a pixel
                // boundary cannot generate extra viscous pressure in tissue.
                if(!(onRight?physical.right:physical.left))return shift;
                double pressure=onRight?-physical.High:physical.Low;
                if(pressure>=limit)return shift;
                double closing=onRight?free.Right-start.Right+priorShift:start.Left-free.Left-priorShift;
                if(!(closing>0))return shift;
                // Smoothly bound the viscous displacement by the side load,
                // motion over one relaxation time and remaining neck range.
                // No load, no extra yield. Respect the opposite wall too.
                double travel=closing*NeckContact.ReleaseTime/dt;
                double extra=1/(1/pressure+1/travel+1/(limit-pressure));
                double amount=pressure+extra;
                if(onRight)return Math.Min(shift,Math.Max(Low+epsilon,-amount));
                return Math.Max(shift,Math.Min(High-epsilon,amount));
            }
        }
        internal double Fit(Rect previous,Rect free,Vector rounding,double centre,Rect core,Rect next,
                            IEnumerable<Rect> solids,double now,double pixelsPerUnit,double unloaded,
                            Vector priorRounding=default(Vector)){
            if(previous.IsEmpty||free.IsEmpty||core.IsEmpty||next.IsEmpty||solids==null||
               !(pixelsPerUnit>0&&unloaded>0&&unloaded<=1)||
               !SensoryTrace.Finite(now+pixelsPerUnit+centre+rounding.X+rounding.Y+priorRounding.X+priorRounding.Y)||
               !SensoryTrace.Finite(previous.Right+previous.Bottom+free.Right+free.Bottom+core.Right+core.Bottom+next.Right+next.Bottom)){
                Clear();return 0;
            }
            double dt=now-last;
            if(dt!=0){
                // Repeated projections of one instant must retain the
                // preceding edge and cannot integrate another relaxation.
                from=previous;
                fromPixel=Rect.Offset(previous,priorRounding);
                double decay=NeckContact.Relaxation(dt);
                interval=decay>0?dt:0;
                priorStrain=strain;
                // Advance from the last constrained pose, not from rest
                // on every draw. Ratios telescope across irregular frames.
                nextAge=releaseAge+interval;
                if(decay>0&&strain!=0&&releaseAge<2*NeckContact.ReleaseTime)
                    decay=Remaining(nextAge)/Remaining(releaseAge);
                relaxed=strain*decay;
                last=now;
            }
            var physical=new SideClearance{Low=double.NegativeInfinity,High=double.PositiveInfinity,First=1};
            var painted=physical;
            var pixel=free;pixel.Offset(rounding);
            bool separate=pixel!=free||fromPixel!=from;
            foreach(var solid in solids){
                if(solid.IsEmpty||NeighbourHabitat.Blocks(core,next,solid))continue;
                physical.Bound(from,free,solid);
                if(separate)painted.Bound(fromPixel,pixel,solid);
            }
            var bounds=separate?physical.WithPixels(painted):physical;
            double limit=NeckContact.YieldLimit(free)*unloaded;
            double offset=free.Left+.5*free.Width-centre;
            double epsilon=1e-8*pixelsPerUnit;
            double rest=relaxed*pixelsPerUnit;
            double shift=bounds.Fit(rest,epsilon);
            shift=bounds.Damped(physical,shift,limit,priorStrain*pixelsPerUnit,interval,from,free,epsilon);
            // Compression cannot extend the neck or cross the support axis.
            if(offset*shift>=0)shift=0;
            else shift=Math.Sign(shift)*Math.Min(Math.Abs(shift),Math.Min(limit,Math.Abs(offset)));
            strain=Math.Abs(shift)<epsilon?0:shift/pixelsPerUnit;
            releaseAge=strain!=0&&shift==rest?nextAge:0;
            return strain*pixelsPerUnit;
        }
    }

    // A unilateral constraint. Only penetration can load the neck. The
    // unloaded translation relaxes monotonically, without pulling the beak
    // towards another animal or cancelling sliding along the contact plane.
    internal sealed class NeckContact
    {
        readonly HeadContour.ContactSpace space=new HeadContour.ContactSpace();
        // Carry displacement in model units between projections. Contact
        // geometry and the returned correction use the current screen pixels.
        Vector strain,relaxed;
        string session;
        double last=Double.NaN;
        internal bool Loaded {get{return strain.LengthSquared>0;}}
        internal bool Constrained {get;private set;}
        internal static double YieldLimit(Rect head){return .12*Math.Min(head.Width,head.Height);}
        internal const double ReleaseTime=1.0/20;
        internal static double Relaxation(double dt){return dt>0&&dt<=.25?Math.Exp(-dt/ReleaseTime):0;}
        internal void Clear(){strain=relaxed=new Vector();session=null;last=Double.NaN;Constrained=false;}
        internal Vector Fit(HeadContour shape,Vector grip,double now,double pixelsPerUnit=1){
            var peer=shape.Peer;
            if(shape.Crown.Bounds.IsEmpty||shape.Beak.Bounds.IsEmpty||!peer.Measured||
                !SensoryTrace.Finite(grip.X)||!SensoryTrace.Finite(grip.Y)||
                !SensoryTrace.Finite(now)||!(pixelsPerUnit>0)||!SensoryTrace.Finite(pixelsPerUnit)){
                Clear();shape.Yield=new Vector();return shape.Yield;
            }
            double dt=now-last;
            if(session!=peer.Session||!(dt>=0&&dt<=.25))relaxed=new Vector();
            else if(dt>0)relaxed=strain*Relaxation(dt);
            // Multiple geometry passes can describe the same instant.
            // Solve each from the load carried over from the preceding instant.
            var shift=relaxed.LengthSquared<1e-10?new Vector():relaxed*pixelsPerUnit;
            last=now;session=peer.Session;
            double limit=YieldLimit(shape.Crown.Bounds);
            var free=shift;
            shift=space.Fit(shape,grip,shift,limit);
            Constrained=shift!=free;
            strain=shift/pixelsPerUnit;
            shape.Yield=shift;
            return shift;
        }
    }
}
