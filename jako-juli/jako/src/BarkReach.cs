using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // At a fixed torso placement, could the existing legs span the gap
    // to the wood at the two existing lateral coordinates? The estimate
    // is read-only. Fitting the rig separately requires obstacle checks.
    internal struct BarkReach
    {
        internal const double Span=2*FootPose.LegLink;
        internal double Longest,MaxPalmChange;
        internal int Reachable,Opposed;

        internal static FootPose OnBark(FootPose source,double offset){
            double x=source.X+offset;
            if(!(Math.Abs(x)<=PerchSurface.HalfLength&&source.Load>=.01&&source.Load<=1&&
                source.Grip>=.9&&source.Grip<=1&&source.Lift==0&&source.Air==0&&source.Tuck==0&&
                source.Repositioning==0&&source.DepthShift==0&&source.Suspension==0&&
                source.RemoteWeight==0&&source.ReleasedCurve==0&&source.ReleaseShift.LengthSquared==0&&
                source.InwardRoom>=0))return null;
            return new FootPose{RightSide=source.RightSide,X=x,Load=source.Load,
                Grip=source.Grip,InwardRoom=source.InwardRoom};
        }

        // A straightened two-link leg cannot reach past its link sum.
        // The drawing rig can stretch there. Reject that case explicitly.
        internal static bool Fits(Point3D hip,Point3D palm,double yaw){
            if(!(hip.Y>palm.Y&&(hip-palm).Length<=Span))return false;
            var hock=LegRig.Hock(hip,palm,yaw);
            return Math.Abs((hip-hock).Length-FootPose.LegLink)<=1e-10&&
                Math.Abs((palm-hock).Length-FootPose.LegLink)<=1e-10;
        }

        internal static BarkReach? Estimate(BirdMotion pose,Vector3D shift){
            if(!SensoryTrace.Finite(shift.LengthSquared)||!SensoryTrace.Finite(pose.Yaw)||
                pose.Crossing||!(pose.Feet[0].X<pose.Feet[1].X))return null;
            var body=FeedingPose.BodyTransform(pose);
            var result=new BarkReach();
            var pads=new double[GripMemory.Pads];
            for(int i=0;i<2;i++){
                var f=pose.Feet[i];
                var local=OnBark(f,shift.X);
                if(local==null)return null;
                var hip=body.Transform(FootPose.Hip(i))+shift;
                var palm=local.Palm;
                double gap=(palm-hip).Length,change=(palm-(f.Palm+shift)).Length;
                if(!SensoryTrace.Finite(gap+change))return null;
                result.Longest=Math.Max(result.Longest,gap);
                result.MaxPalmChange=Math.Max(result.MaxPalmChange,change);
                if(!Fits(hip,palm,pose.Yaw))continue;
                result.Reachable++;
                // Use the ordinary finite-branch overlap rule on copies.
                // A midpoint near a cut end may have no wood beneath it.
                PlantarSense.ReadPads(local,pads,0);
                double front=0,back=0;
                for(int j=0;j<6;j++){front+=pads[j];back+=pads[j+6];}
                if(front>1e-8&&back>1e-8)result.Opposed++;
            }
            return result;
        }
    }
}
