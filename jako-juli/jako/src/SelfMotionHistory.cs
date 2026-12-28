using System;
using System.Collections.Generic;
using System.Drawing;

namespace Tunek
{
    // Recent support-relative body positions in physical desktop pixels. No images are stored.
    internal sealed class SelfMotionHistory
    {
        struct Pose {
            public DateTime At;
            public PointF? Position;
        }
        readonly List<Pose> poses=new List<Pose>(256);
        int first;
        PointF reference,scaleReference;

        internal bool HasSamples {get{return poses.Count>0;}}
        internal void Clear(){poses.Clear();first=0;}

        static bool Measured(PointF p){return SensoryTrace.Finite(p.X)&&SensoryTrace.Finite(p.Y);}

        internal bool Record(DateTime now,PointF position,PointF referencePoint,PointF secondPoint)
        {
            PointF? sample=Measured(position)&&Measured(referencePoint)&&Measured(secondPoint)?(PointF?)position:null;
            bool continuous=false;
            if(HasSamples){
                var last=poses[poses.Count-1];
                bool sameGrid=reference==referencePoint&&scaleReference==secondPoint;
                if(now==last.At){
                    // Repainting cannot evict older positions. Two different
                    // poses stamped at the same instant have no known order.
                    if(sameGrid){
                        if(sample.HasValue&&sample==last.Position)return true;
                        last.Position=null;poses[poses.Count-1]=last;return false;
                    }
                    sample=null;
                }
                continuous=sample.HasValue&&last.Position.HasValue&&sameGrid&&
                    now>last.At&&(now-last.At).TotalSeconds<=.40;
            }
            if(!continuous)Clear();
            reference=referencePoint;scaleReference=secondPoint;
            poses.Add(new Pose{At=now,Position=sample});
            // The pose just before the oldest accepted capture can still
            // be on screen at that instant. Keep it until its successor takes over.
            while(first+1<poses.Count&&(now-poses[first+1].At).TotalSeconds>=PeerAttention.VisualLifetime)first++;
            if(first>=256&&first>=poses.Count/2){poses.RemoveRange(0,first);first=0;}
            return continuous;
        }

        internal PointF? At(DateTime capture)
        {
            // The desktop holds the last submitted pose until a new pose is drawn.
            if(!HasSamples||capture<poses[first].At||
                (poses[poses.Count-1].At-capture).TotalSeconds>PeerAttention.VisualLifetime)return null;
            int lo=first,hi=poses.Count-1;
            while(lo<hi){
                int mid=lo+(hi-lo+1)/2;
                if(poses[mid].At<=capture)lo=mid;else hi=mid-1;
            }
            return (capture-poses[lo].At).TotalSeconds<=.40?poses[lo].Position:null;
        }
    }
}
