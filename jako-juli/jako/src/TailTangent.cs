using System;
using System.Windows;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        // Origin at the top corner, x towards the exposed flank, y down.
        // The solid occupies x <= 0, y >= 0. For a nonnegative k, y <= k*x
        // keeps a point outside the interior. Find the steepest such line
        // containing the whole previous fan on the free side. A common line
        // for both poses also separates every linearly swept triangle.
        internal struct TailLine {
            double slope,height;
            internal double Ceiling(double outward){return height+slope*outward;}
            internal static bool Fit(Point[] before,Point[] after,Vector prior,Rect wall,
                                     double side,double column,out TailLine line){
                line=default(TailLine);
                double edge=side>0?wall.Right:wall.Left;
                double lower=0,upper=double.PositiveInfinity;
                foreach(var vertex in before){
                    double x=side*(vertex.X+prior.X-edge),y=vertex.Y+prior.Y-wall.Top;
                    if(x<0)upper=Math.Min(upper,y/x);
                    else if(x>0)lower=Math.Max(lower,y/x);
                    else if(y>0)return false;
                }
                if(upper<lower||!SensoryTrace.Finite(upper))return false;
                double limit=double.PositiveInfinity;
                foreach(var vertex in after){
                    double x=side*(vertex.X+column-edge);
                    limit=Math.Min(limit,wall.Top-vertex.Y+upper*x);
                }
                if(!SensoryTrace.Finite(limit))return false;
                line.slope=upper;line.height=limit;
                return true;
            }
        }

        // TailSlide has already found an outward, integral column beside
        // the obstacle. A full normal stop can still throw the trunk back
        // up even though the feather is leaving. Try a shorter correction.
        Vector TailTangent(Rect[] regions,Rect[] solids,Rect wall,Vector desired,Vector stop,double width,bool splitHead){
            if(previousParts==null||previousParts.Length!=regions.Length||!NotFixture(wall))return stop;
            double side=Math.Sign(stop.X-desired.X);
            TailLine exact,drawn;
            if(!TailLine.Fit(lastMesh,tailMesh,new Vector(),wall,side,stop.X,out exact)||
               !TailLine.Fit(lastMesh,tailMesh,previousRounding,wall,side,stop.X,out drawn))return stop;

            // Quarter pixels include both sides of ties to even. Limit the
            // search by strip width, original lift and a fixed work budget.
            double distance=Math.Min(width,desired.Y-stop.Y);
            var best=stop;
            const double tolerance=1e-7;
            // The first trial keeps the same screen column but allows
            // continuous contact at its inner edge. The fan itself still
            // has to clear, including when a half pixel rounds inward.
            var fan=regions[BodyProjection.Tail];
            double inner=StopPixel(fan.X,fan.Width,wall.Left,wall.Right,side,true);
            for(int q=-1;q<128;q++){
                double x=q<0?inner:stop.X+side*(q*.25);
                if((x-desired.X)*side<=0)continue;
                if((x-desired.X)*side>distance)break;
                double y=exact.Ceiling(side*(x-stop.X));
                double pixel=drawn.Ceiling(side*(Math.Round(x)-stop.X));
                // No descent beyond the free pose. Both the continuous
                // shift and the actual overlay translation must clear.
                double high=Math.Min(y,Math.Floor(pixel)+.5)-tolerance;
                // If only the lateral stop improves, keep the old height
                // and let the full sweep below check this shorter slide.
                var candidate=new Vector(x,Math.Max(stop.Y,Math.Min(desired.Y,high)));
                if(candidate.Y<best.Y||(candidate-desired).LengthSquared>=(best-desired).LengthSquared||
                    !SmallerCorrection(regions,desired,stop,candidate))continue;
                best=candidate;
            }
            if(best==stop)return stop;
            // Keep the original stop unless the entire body clears every
            // surface in one unmodified sweep. Sliding is off in this call.
            bool safe;Rect hit;
            var checkedPose=SolveSweep(regions,best,solids,true,false,out hit,splitHead,new Vector(),out safe);
            return safe&&hit.IsEmpty&&checkedPose==best?best:stop;
        }

        // A straight chord may cut the corner even when a descending
        // feather can slide to its exposed side and leave from there.
        // Use the same intermediate projection for the entire bird. Edges
        // take their final x at the initial y, then lower to their final y.
        // Only the matched feather strips can replace a blocked chord.
        internal static bool ClearCornerLegs(Rect start,Rect end,Rect wall,bool feather){
            if(start.IsEmpty||end.IsEmpty)return start.IsEmpty&&end.IsEmpty;
            var middle=new Rect(end.Left,start.Top,end.Width,start.Height);
            return !NeighbourHabitat.Blocks(start,middle,wall)&&!NeighbourHabitat.Blocks(middle,end,wall)&&
                (feather||!NeighbourHabitat.Blocks(start,end,wall));
        }

        bool ClearSlide(Rect[] regions,Rect[] solids,Vector next,bool splitHead){
            var rounded=new Vector(Math.Round(next.X),Math.Round(next.Y));
            foreach(var solid in solids){
                bool skin=Peer.IsBodyPart(solid)&&NotFixture(solid);
                Rect[] prior;
                var shape=SweepShape(regions,solid,out prior,splitHead);
                if(prior==null||prior.Length!=shape.Length)return false;
                var wall=solid;
                if(!skin)wall.Inflate(1,1);
                // A fixture retains the full fan envelope and its margin.
                // All strips, including ones clear on the original straight
                // path, must clear both legs against every body surface.
                int count=shape.Length+(skin?tailPanels.Length:0);
                for(int i=0;i<count;i++){
                    if(skin&&i==BodyProjection.Tail)continue;
                    int j=i-shape.Length;
                    var a=j>=0?lastTail[j]:prior[i];
                    var b=j>=0?tailPanels[j]:shape[i];
                    if(a.IsEmpty&&b.IsEmpty)continue;
                    if(a.IsEmpty||b.IsEmpty||
                       !ClearCornerLegs(a,Rect.Offset(b,next),wall,j>=0)||
                       !ClearCornerLegs(Rect.Offset(a,previousRounding),Rect.Offset(b,rounded),wall,j>=0))
                        return false;
                }
            }
            return true;
        }

        // The enclosing fan can extend past every measured strip. Use the
        // nearest whole translation that clears ALL strips on the same side.
        // With a fractional stop the release can start half a pixel inside
        // the displayed column. The first longer interval exposes that gap.
        internal static double TailColumn(Rect[] strips,Rect wall,double free,double stop){
            double side=Math.Sign(stop-free),column=free;
            if(side==0||wall.IsEmpty)return stop;
            foreach(var strip in strips){
                if(strip.IsEmpty)continue;
                double x=StopPixel(strip.X,strip.Width,wall.Left,wall.Right,side,false);
                if(side*(x-column)>0)column=x;
            }
            return column!=free&&side*(stop-column)>0?column:stop;
        }

        // Spend at most the length of the original constrained step on
        // the two legs combined. Debit the proposed lateral distance from
        // that budget separately for continuous and rounded coordinates.
        internal static Vector CornerBudget(Vector step,Vector rounding,Vector free,Vector stop,double column){
            var held=step+stop;
            if(held.Y>=0||step.Y+free.Y<=0||column<Math.Min(free.X,stop.X)||column>Math.Max(free.X,stop.X))
                return stop;
            double remaining=held.Length-Math.Abs(step.X+column);
            var prior=step-rounding;
            var shown=prior+new Vector(Math.Round(stop.X),Math.Round(stop.Y));
            double lateral=Math.Abs(prior.X+Math.Round(column));
            double pixel=Math.Floor(shown.Length-lateral-prior.Y);
            double y=Math.Min(free.Y,Math.Min(remaining-step.Y,pixel+.5-1e-7));
            if(!SensoryTrace.Finite(y)||step.Y+y<0||y<=stop.Y||
                lateral+Math.Abs(prior.Y+Math.Round(y))>shown.Length+1e-8)return stop;
            return new Vector(column,y);
        }

        Vector CornerSlide(Rect[] regions,Rect[] solids,Vector free,Vector stop,bool splitHead,Rect wall){
            if(previousParts==null||previousParts.Length!=regions.Length||
                previousParts[0].IsEmpty||regions[0].IsEmpty)return stop;
            var step=((regions[0].TopLeft-previousParts[0].TopLeft)+
                      (regions[0].BottomRight-previousParts[0].BottomRight))*.5;
            if(step.Y+stop.Y>=0||step.Y+free.Y<=0)return stop;
            double column=TailColumn(tailPanels,wall,free.X,stop.X);
            if(column!=stop.X){
                var edge=CornerBudget(step,previousRounding,free,stop,column);
                if(SmallerCorrection(regions,free,stop,edge)&&ClearSlide(regions,solids,edge,splitHead))
                    return edge;
            }
            // A second surface can still block the shorter slide. Retry
            // the previously checked column before keeping the full stop.
            var next=CornerBudget(step,previousRounding,free,stop,stop.X);
            if(!SmallerCorrection(regions,free,stop,next)||!ClearSlide(regions,solids,next,splitHead))return stop;
            return next;
        }
    }
}
