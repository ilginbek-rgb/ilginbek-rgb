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
        static double OutsideColumn(Rect[] strips,Rect wall,double free,double side){
            double column=free;
            foreach(var strip in strips){
                if(strip.IsEmpty)continue;
                double x=StopPixel(strip.X,strip.Width,wall.Left,wall.Right,side,false);
                if(side*(x-column)>0)column=x;
            }
            return column;
        }
        internal static double TailColumn(Rect[] strips,Rect wall,double free,double stop){
            double side=Math.Sign(stop-free);
            if(side==0||wall.IsEmpty)return stop;
            double column=OutsideColumn(strips,wall,free,side);
            return column!=free&&side*(stop-column)>0?column:stop;
        }

        // A rotating feather may be closing in while the trunk is already
        // leaving. Only consider a strip straddling the same exposed corner
        // in both projections, with the old pose still above the surface.
        internal static double ExposedCorner(Rect start,Rect end,Rect wall){
            if(start.IsEmpty||end.IsEmpty||wall.IsEmpty||start.Bottom>wall.Top||end.Bottom<=wall.Top)return 0;
            double mid=wall.Left+.5*wall.Width;
            if(end.Left>mid&&end.Left<=start.Left&&start.Left<wall.Right&&
               Math.Min(start.Right,end.Right)>wall.Right)return end.Width;
            if(end.Right<mid&&end.Right>=start.Right&&start.Right>wall.Left&&
               Math.Max(start.Left,end.Left)<wall.Left)return -end.Width;
            return 0;
        }

        // Spend at most the length of the original constrained step on
        // the two legs combined. Debit the proposed lateral distance from
        // that budget separately for continuous and rounded coordinates.
        internal static Vector CornerBudget(Vector step,Vector rounding,Vector free,Vector stop,double column,double reach=0){
            var held=step+stop;
            if(step.Y+free.Y<=0)return stop;
            if(reach==0){
                if(column<Math.Min(free.X,stop.X)||column>Math.Max(free.X,stop.X))return stop;
                // A step can continue down yet overshoot sideways. Shorten
                // that slide only along the trunk's existing outward motion.
                if(held.Y>=0&&(column==stop.X||(step.X+free.X)*(column-free.X)<=0))return stop;
            }else if(held.Y>=0||stop.X!=free.X||held.X*reach<=0||column!=Math.Round(column)||
                     (column-free.X)*reach<=0||Math.Abs(column-free.X)>Math.Min(Math.Abs(reach),free.Y-stop.Y))
                return stop;
            double remaining=held.Length-Math.Abs(step.X+column);
            var prior=step-rounding;
            var shown=prior+new Vector(Math.Round(stop.X),Math.Round(stop.Y));
            double lateral=Math.Abs(prior.X+Math.Round(column));
            double pixel=Math.Floor(shown.Length-lateral-prior.Y);
            double y=Math.Min(free.Y,Math.Min(remaining-step.Y,pixel+.5-1e-7));
            if(reach!=0&&((prior.X+column)*reach<=0||prior.Y+Math.Round(y)<0))return stop;
            if(held.Y>=0&&(prior.Y+Math.Round(y)<0||lateral>=Math.Abs(shown.X)))return stop;
            if(!SensoryTrace.Finite(y)||step.Y+y<0||y<=stop.Y||
                lateral+Math.Abs(prior.Y+Math.Round(y))>shown.Length+1e-8)return stop;
            return new Vector(column,y);
        }

        Vector CornerSlide(Rect[] regions,Rect[] solids,Vector free,Vector stop,bool splitHead,Rect wall,double reach){
            if(previousParts==null||previousParts.Length!=regions.Length||
                previousParts[0].IsEmpty||regions[0].IsEmpty)return stop;
            var step=((regions[0].TopLeft-previousParts[0].TopLeft)+
                      (regions[0].BottomRight-previousParts[0].BottomRight))*.5;
            if(step.Y+free.Y<=0)return stop;
            // Without a lateral stop, require an actual whole column
            // clearing the fan. Do not retry the old vertical line.
            if(reach!=0){
                double outside=OutsideColumn(tailPanels,wall,free.X,Math.Sign(reach));
                var candidate=CornerBudget(step,previousRounding,free,stop,outside,reach);
                return SmallerCorrection(regions,free,stop,candidate)&&ClearSlide(regions,solids,candidate,splitHead)
                    ?candidate:stop;
            }
            double column=TailColumn(tailPanels,wall,free.X,stop.X);
            if(column!=stop.X){
                var edge=CornerBudget(step,previousRounding,free,stop,column);
                if(SmallerCorrection(regions,free,stop,edge)&&ClearSlide(regions,solids,edge,splitHead))
                    return edge;
            }
            // A second surface can still block the shorter slide. Retry
            // the previously checked column before keeping the full stop.
            if(step.Y+stop.Y>=0)return stop;
            var next=CornerBudget(step,previousRounding,free,stop,stop.X);
            if(!SmallerCorrection(regions,free,stop,next)||!ClearSlide(regions,solids,next,splitHead))return stop;
            return next;
        }
    }
}
