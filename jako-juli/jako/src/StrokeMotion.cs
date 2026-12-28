using System;
using System.Windows;

namespace Tunek
{
    // At a turn, a pixel crossing can follow several identical positions.
    // Estimating each short leg in isolation can make that crossing look
    // like a fast stroke. Keep only the last two nonzero displacements and
    // accumulated speed moments, never cursor positions or frame history.
    internal struct StrokeMotion
    {
        struct Crossing
        {
            internal Vector Delta;
            internal double Midpoint,Duration;
        }
        Crossing previous,last;
        double pixel,distance,weighted,firstCorrection;
        int passes;
        bool reversed,subpixel;

        static Vector Aligned(Vector v,Vector reference){
            // Distance along a returning stroke does not cancel the outward leg.
            return v*reference<0?-v:v;
        }
        double Contribution(Crossing next,bool edge=false){
            Vector delta=last.Delta,chord=new Vector();
            double elapsed=0;
            if(previous.Duration>0){
                chord+=delta+Aligned(previous.Delta,delta);
                elapsed+=last.Midpoint-previous.Midpoint;
            }
            if(next.Duration>0){
                chord+=delta+Aligned(next.Delta,delta);
                elapsed+=next.Midpoint-last.Midpoint;
            }
            Vector velocity=delta/last.Duration;
            if(elapsed>0){
                // Between two crossing midpoints the displacement is half
                // the sum of the adjacent steps. Weight that estimate by
                // squared relative pixel uncertainty. Well resolved jumps
                // retain the speed measured within their own interval.
                double share=edge?1:Math.Min(1,4*pixel*pixel/delta.LengthSquared);
                velocity+=share*(chord/(2*elapsed)-velocity);
            }
            return delta.Length*Life.Unit(velocity.Length/CursorPass.FullSpeed);
        }
        internal void Add(TouchSense point,double now,double dt,bool newPass){
            if(point.Pixel==0)subpixel=true;
            if(subpixel)return;
            if(newPass&&passes<int.MaxValue)passes++;
            var next=new Crossing{Delta=point.Step,Duration=dt,Midpoint=now-.5*dt};
            if(last.Duration>0){
                if(last.Delta*next.Delta<0)reversed=true;
                double part=Contribution(next);
                // The first and last intervals may include rest. For an
                // uninterrupted stroke use the neighbouring midpoint at
                // both ends. Preserve the original estimate for turns.
                if(previous.Duration==0)firstCorrection=Contribution(next,true)-part;
                weighted+=part;
                distance+=last.Delta.Length;
            }
            pixel=point.Pixel;
            previous=last;last=next;
        }
        internal double? StraightRate {
            get {
                if(subpixel||reversed||previous.Duration<=0)return null;
                double sum=weighted+firstCorrection+Contribution(new Crossing(),true);
                return Life.Unit(sum/(distance+last.Delta.Length));
            }
        }
        internal double Refine(double length,double original){
            // A straight pass and a single bend already have a constrained
            // velocity estimate. More changes of velocity give more weight
            // to local estimates. Repeated frames do not create passes.
            if(subpixel||!reversed||passes<=2)return original;
            double speed=(weighted+Contribution(new Crossing()))/(distance+last.Delta.Length);
            double share=1-1.0/(passes-1);
            return original+share*(length*speed-original);
        }
    }
}
