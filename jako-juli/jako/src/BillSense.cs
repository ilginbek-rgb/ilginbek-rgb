using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Short-term timing memory of the sampled bill surface. The two
    // transitions are bracketed, never interpolated from the motor phase.
    internal struct BillPauses
    {
        double? releasedAfter;
        double clearBy,largestLow,smallestHigh;
        internal int Count {get;private set;}
        internal double Low {get;private set;}
        internal double High {get;private set;}
        // Distance separating the two most restrictive intervals. Zero
        // means a common pause is still possible at this resolution.
        internal double MinimumSpread {get{return Math.Max(0,largestLow-smallestHigh);}}
        internal void Observe(double before,double now,bool? prior,bool? hit,bool changedSurface){
            if(!hit.HasValue||!prior.HasValue){
                this=new BillPauses();return;
            }
            // Do not infer motion across a replacement of the food.
            // Completed observations belong to the same sensing session.
            if(changedSurface){releasedAfter=null;return;}
            if(prior==hit)return;
            if(hit==false){
                releasedAfter=before;clearBy=now;return;
            }
            if(!releasedAfter.HasValue)return;
            // Each gap has its own exit and entry. Enlarge the two
            // differences by the clock precision before comparing them.
            double margin=2*VisualClock.RoundingAllowance(now);
            Low=Math.Max(0,before-clearBy-margin);
            High=now-releasedAfter.Value+margin;
            largestLow=Math.Max(largestLow,Low);
            smallestHigh=Count==0?High:Math.Min(smallestHigh,High);
            if(Count<int.MaxValue)Count++;
            releasedAfter=null;
        }
    }

    // A landmark path and a sampled mesh overlap. Neither measures
    // force, classifies food, transfers mass or controls the feeding cycle.
    internal sealed class BillSense
    {
        const double MaxStep=.100;
        object epoch,scene;
        Point3D previous;
        double stamp,priorIntake;
        // Eaten is the cumulative quantity transferred into the crop.
        // Never feed this comparison back into the timing of the next bite.
        // Sampled sheet intersection and swept landmark have different
        // clocks. Never interpolate a sheet hit from the landmark.
        struct Sample {
            internal bool? Overlap;
            internal double At;
            internal object Fill;
            internal double? Last,Low,High,Peak;
            internal BillContact? Contact;
            internal BillAdaptation? Adaptation;
            internal BillPauses Pauses;
            internal BillLift Lift;
            internal BillPieces Common;
            internal double Since;
            internal void Next(double time,object fill,bool? overlap,double? clearance,BillContact? contact,BillPosture? posture){
                Adaptation=BillAdaptation.Next(Adaptation,time-At,overlap,contact,Fill!=fill);
                Pauses.Observe(At,time,Overlap,overlap,Fill!=fill);
                Lift.Observe(Overlap,overlap,Fill!=fill,posture);
                // Only a piece present in every measured sample survives.
                // Co-occurrence on two neighbours cannot bridge a switch.
                if(overlap==true&&contact.HasValue&&contact.Value.Any){
                    if(Fill!=fill||!Contact.HasValue){
                        Common=contact.Value.Pieces;Since=time;
                    }else Common.Retain(contact.Value.Pieces);
                    Contact=contact;
                }else Contact=null;
                if(overlap==true){
                    Last=time;
                    // Retain one maximum per observed run. A denser stream
                    // can reveal a missed peak, never sum the same load twice.
                    if(Fill!=fill||Overlap!=true)Peak=null;
                    if(clearance.HasValue&&SensoryTrace.Finite(clearance.Value)&&clearance>=0)
                        Peak=Math.Max(Peak??0,clearance.Value);
                    // Bound a change only between different observations
                    // on the same food. Repeated positives are one run.
                    if(Fill!=fill||!Overlap.HasValue)Low=High=null;
                    else if(Overlap==false){Low=At;High=time;}
                }
                At=time;Fill=fill;Overlap=overlap;
            }
        }
        Sample priorPatch,currentPatch;
        internal BillLift Lift {get{return currentPatch.Lift;}}
        internal BillPauses Pauses {get{return currentPatch.Pauses;}}
        internal BillContact? Contact {get{return currentPatch.Contact;}}
        internal BillAdaptation? Adaptation {get{return currentPatch.Adaptation;}}
        internal int? CommonPieces {get{return Contact.HasValue?currentPatch.Common.Count:null;}}
        internal double? SampleSpan {get{return Contact.HasValue?(double?)(stamp-currentPatch.Since):null;}}
        internal double? LastPatch {get{return currentPatch.Last;}}
        internal double? PatchStartAfter {get{return currentPatch.Low;}}
        internal double? PatchStartBy {get{return currentPatch.High;}}
        internal double? PeakClearance {get{return currentPatch.Peak;}}
        internal double? PatchLag {get;private set;}
        internal bool? PatchNow {get{return currentPatch.Overlap;}}
        internal double? TransferAt {get;private set;}
        internal double? TransferLag {get;private set;}
        internal double? LastCrossing {get;private set;}
        internal double? LastInterval {get;private set;}
        internal bool Measured {get;private set;}
        internal void Clear(){
            priorPatch=currentPatch=new Sample();PatchLag=null;
            scene=epoch=null;Measured=false;LastCrossing=LastInterval=TransferAt=TransferLag=null;
        }
        internal bool Current(double now){
            return Measured&&now>=stamp&&CameraTimeline.WithinGap(now,stamp,MaxStep);
        }
        internal void Observe(double now,Point3D hook,PerchFurniture home,double intake=0,bool? patch=null,
            double? clearance=null,BillContact? contact=null,BillPosture? posture=null){
            if(!SensoryTrace.Finite(now)||now<0||!SensoryTrace.Finite(intake)||intake<0||!SensoryTrace.Finite(hook.X)||
                !SensoryTrace.Finite(hook.Y)||!SensoryTrace.Finite(hook.Z)||home==null){
                Clear();return;
            }
            if(scene!=home.BillFrame||now<stamp||intake<priorIntake||!CameraTimeline.WithinGap(now,stamp,MaxStep))
                Clear();
            // The life tick closes a one-second interval before we receive
            // the new pose. Only a crossing already observed in that interval
            // can accompany the transfer. Missing evidence stays unknown.
            if(scene!=null&&intake>priorIntake&&Math.Floor(now)>Math.Floor(stamp)){
                double end=Math.Floor(now);
                TransferAt=end;
                PatchLag=LastPatch>end-1&&LastPatch<=end?end-LastPatch:null;
                TransferLag=LastCrossing>end-1&&LastCrossing<=end?end-LastCrossing:null;
            }
            // A second pass at this timestamp replaces just this sample.
            if(now!=stamp)priorPatch=currentPatch;
            currentPatch=priorPatch;
            currentPatch.Next(now,home.FoodEpoch,patch,clearance,contact,posture);
            // A new fill starts a fresh segment without erasing a crossing
            // witnessed on the old surface before that fill changed.
            if(epoch!=home.FoodEpoch){epoch=null;Measured=false;}
            // The interval is open at its start and closed at its end.
            // A correction at the same time only replaces the next anchor.
            if(epoch!=null&&now>stamp){
                Measured=true;
                double last=home.FoodCrossing(previous,hook);
                if(last>0){
                    LastCrossing=stamp+last*(now-stamp);
                    LastInterval=now-stamp;
                }
            }
            previous=hook;stamp=now;epoch=home.FoodEpoch;scene=home.BillFrame;priorIntake=intake;
        }
    }

    // One immutable copy per distinct mesh, shared by all its instances.
    // Small blocks keep most of the bed out of a short local sweep.
    internal sealed partial class BillSurface
    {
        const int Block=3*24;
        readonly Point3D[] points;
        readonly int[] indices;
        readonly Rect3D[] boxes;
        internal BillSurface(MeshGeometry3D mesh){
            points=new Point3D[mesh.Positions.Count];mesh.Positions.CopyTo(points,0);
            indices=new int[mesh.TriangleIndices.Count];mesh.TriangleIndices.CopyTo(indices,0);
            boxes=new Rect3D[(indices.Length+Block-1)/Block];
            for(int i=0;i<boxes.Length;i++){
                var box=Rect3D.Empty;
                for(int j=i*Block;j<Math.Min(indices.Length,(i+1)*Block);j++)
                    box.Union(points[indices[j]]);
                boxes[i]=box;
            }
        }
        // Two-sided plane crossing, followed by three oriented edge tests.
        // Tolerances resolve numerical ties, not a physical receptor radius.
        internal static double Cross(Point3D a,Point3D b,Point3D c,Point3D p,Point3D q){
            var n=Vector3D.CrossProduct(b-a,c-a);
            double size=n.LengthSquared;
            if(size<=1e-28)return 0;
            double first=Vector3D.DotProduct(n,p-a),last=Vector3D.DotProduct(n,q-a);
            double tie=2e-14*Math.Sqrt(size);
            if(Math.Abs(first)<=tie)return 0;
            if(Math.Abs(last)<=tie)last=0;
            if((first>0&&last>0)||(first<0&&last<0))return 0;
            double t=first/(first-last);
            if(!(t>0&&t<=1))return 0;
            var hit=t==1?q:p+(q-p)*t;
            double edge=-size*2e-11;
            if(Vector3D.DotProduct(n,Vector3D.CrossProduct(b-a,hit-a))<edge||
                Vector3D.DotProduct(n,Vector3D.CrossProduct(c-b,hit-b))<edge||
                Vector3D.DotProduct(n,Vector3D.CrossProduct(a-c,hit-c))<edge)return 0;
            return t;
        }
        internal double Latest(Point3D p,Point3D q){
            double last=0;
            for(int i=0;i<boxes.Length;i++){
                if(!Overlaps(boxes[i],p,q))continue;
                int end=Math.Min(indices.Length,(i+1)*Block);
                for(int j=i*Block;j<end;j+=3){
                    double at=Cross(points[indices[j]],points[indices[j+1]],points[indices[j+2]],p,q);
                    if(at>last)last=at;
                }
            }
            return last;
        }
        internal static bool Overlaps(Rect3D b,Point3D p,Point3D q){
            const double e=1e-12;
            return !b.IsEmpty&&Math.Min(p.X,q.X)<=b.X+b.SizeX+e&&Math.Max(p.X,q.X)>=b.X-e&&
                Math.Min(p.Y,q.Y)<=b.Y+b.SizeY+e&&Math.Max(p.Y,q.Y)>=b.Y-e&&
                Math.Min(p.Z,q.Z)<=b.Z+b.SizeZ+e&&Math.Max(p.Z,q.Z)>=b.Z-e;
        }
    }

    sealed partial class PerchFurniture
    {
        readonly Dictionary<MeshGeometry3D,BillSurface> foodMeshes=new Dictionary<MeshGeometry3D,BillSurface>();
        internal readonly object BillFrame=new object();
        internal object FoodEpoch {get;private set;}
        BillSurface SurfaceOf(GeometryModel3D piece){
            var geometry=(MeshGeometry3D)piece.Geometry;
            BillSurface mesh;
            if(!foodMeshes.TryGetValue(geometry,out mesh)){
                mesh=new BillSurface(geometry);foodMeshes.Add(geometry,mesh);
            }
            return mesh;
        }
        double SurfaceCrossing(GeometryModel3D piece,Point3D p,Point3D q){
            if(!BillSurface.Overlaps(piece.Bounds,p,q))return 0;
            var inverse=piece.Transform.Value;inverse.Invert();
            return SurfaceOf(piece).Latest(inverse.Transform(p),inverse.Transform(q));
        }
        // Only geometry attached to the food group can supply evidence.
        // The metal rim, painted texture and carried pellet are excluded.
        internal double FoodCrossing(Point3D before,Point3D after){
            // Skip the WPF subtree entirely when both samples lie beyond
            // the maximum lateral span of the dish on the same side.
            if(Math.Min(before.X,after.X)>FoodX+RimRadius||Math.Max(before.X,after.X)<FoodX-RimRadius||
                before==after||food.Children.Count==0||!BillSurface.Overlaps(food.Bounds,before,after))return 0;
            var inverse=foodLevel.Value;inverse.Invert();
            var p=inverse.Transform(before);var q=inverse.Transform(after);
            double last=0;
            foreach(var part in food.Children){
                if(part==bed){
                    var unscale=bedSize.Value;unscale.Invert();
                    last=Math.Max(last,SurfaceCrossing((GeometryModel3D)bed.Children[0],unscale.Transform(p),unscale.Transform(q)));
                }else last=Math.Max(last,SurfaceCrossing((GeometryModel3D)part,p,q));
            }
            return last;
        }
    }
}
