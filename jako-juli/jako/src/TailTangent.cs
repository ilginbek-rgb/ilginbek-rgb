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
    }
}
