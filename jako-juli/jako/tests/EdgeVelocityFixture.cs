using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    // Test assembly only. Exercise the same projection and inverse used
    // by the renderer and the clearance solver, without creating a bird.
    internal sealed partial class RoomTravel
    {
        double EdgePhase(double cost){
            double a=0,b=1;
            for(int j=0;j<52;j++){
                double mid=(a+b)*.5;
                if(DistanceAtTime(mid)<cost)a=mid;else b=mid;
            }
            return (a+b)*.5;
        }
        double ProgressSample(double t){
            return AirProgress(FlightPath.Push+t*(FlightPath.Contact-FlightPath.Push));
        }
        double DistanceSample(double t){
            return SamplePath(pathLength,ProgressSample(t));
        }
        internal double[] EdgeVelocity(int shape,int side,double scale,double height){
            // Distances are projected pixels. Compare curves with the same
            // nominal run, including a straight path and a straight slope.
            departure=new Point();
            toDepth=shape==4?-2.8*scale:shape==5?-1.6*scale:0;
            var arrival=new Point(side*7*scale,scale*(shape==1?-2:shape==5?.4:0));
            for(int i=1;i<PathSegments;i++){
                double u=Knot(i),arch=4*u*(1-u),wave=Math.Sin(2*Math.PI*u);
                double rise=shape==2?1.8*arch:shape==3?.6*wave*wave:shape==5?2.25*arch*arch:0;
                pathRise[i]=rise*scale;
            }
            IntegratePath(arrival,height*scale);
            if(turnTime==null)throw new Exception("Unavailable turn clock");
            var phases=new double[PathSegments+1];
            double length=pathLength[PathSegments],total=turnTime[PathSegments];
            double knotError=0,reverseError=0,jump=0;
            phases[PathSegments]=1;
            for(int i=1;i<PathSegments;i++){
                phases[i]=EdgePhase(turnTime[i]/total);
                knotError=Math.Max(knotError,Math.Abs(ProgressSample(phases[i])-Knot(i)));
            }
            int worst=0;
            for(int i=1;i<PathSegments;i++){
                // One-sided three-point derivatives with the same small
                // step on both sides. Measure the scalar speed along the
                // polyline, not a component that changes with orientation.
                double t=phases[i],h=.01*Math.Min(t-phases[i-1],phases[i+1]-t);
                double p=DistanceSample(t);
                double left=(4*(p-DistanceSample(t-h))-(p-DistanceSample(t-2*h)))/(2*h);
                double right=(4*(DistanceSample(t+h)-p)-(DistanceSample(t+2*h)-p))/(2*h);
                if(!(left>0&&right>0))throw new Exception("Distance went backwards");
                double mismatch=2*Math.Abs(left-right)/(left+right);
                if(mismatch>jump){jump=mismatch;worst=i;}
            }
            double previous=-1;
            for(int i=0;i<=PathSegments*4;i++){
                double u=i/(4.0*PathSegments);
                double roundTrip=ProgressSample(TimeAtDistance(u));
                if(roundTrip<previous)throw new Exception("Reversed projection");
                previous=roundTrip;
                reverseError=Math.Max(reverseError,Math.Abs(SamplePath(pathLength,roundTrip)-SamplePath(pathLength,u)));
            }
            return new double[]{shape,side,scale,height,length/scale,total/scale,jump,worst,
                reverseError,knotError,ProgressSample(0),ProgressSample(1)};
        }
    }

    public static partial class Checks
    {
        static double[][] EdgeVelocitySweep(){
            var rows=new List<double[]>();
            for(int shape=0;shape<6;shape++)
            foreach(int side in new[]{-1,1})
            foreach(double scale in new[]{64,113,176})
            foreach(double height in new[]{.55,1,1.9})
                rows.Add(new RoomTravel().EdgeVelocity(shape,side,scale,height));
            return rows.ToArray();
        }
    }
}
