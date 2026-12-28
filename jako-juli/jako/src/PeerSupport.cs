using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    // One point of support for the peer animal. Furniture stays in the
    // original plane even when both share one P3D1 vertex buffer.
    internal sealed class PeerSupport
    {
        internal readonly double Y,Depth,Near,Far;
        internal PeerSupport(double y,double depth,double near,double far){
            Y=y;Depth=depth;Near=near;Far=far;
        }
    }

    internal sealed partial class NeighbourHabitat
    {
        internal bool HasSupportReport;
        internal PeerSupport Support;
        internal double? FrontDepth;
        internal void ReadSupport(IDictionary<string,object> data){
            // A malformed extension cannot invalidate the normal rectangles
            // used for obstacle checks, nor yield a contact at the home perch.
            try{
                if(Hollow){
                    var front=Fields(data,"frontWall");
                    if(front!=null&&front.ContainsKey("depthPx")){
                        double z=Number(front,"depthPx");
                        if(!Projection.IsEmpty&&z>=DepthPx&&z<=DepthPx+Projection.Width)FrontDepth=z;
                    }
                    return;
                }
                HasSupportReport=data.ContainsKey("support");
                if(!HasSupportReport||!data.ContainsKey("inNest")||!true.Equals(data["inNest"]))return;
                var point=Fields(data,"support");
                if(point==null)return;
                double y=Number(point,"y"),depth=Number(point,"depthPx");
                var extent=Fields(data,"bodyDepth");
                if(extent==null)return;
                // near and far already include the shift. Adding it to
                // either endpoint again would move the entire interval.
                double near=Number(extent,"nearPx"),far=Number(extent,"farPx");
                double span=Math.Max(Body.Width,Body.Height);
                if(Math.Abs(y)<=131072&&depth<0&&depth>=-4096&&far<=near&&far>=-16384&&near<=16384&&
                    Math.Abs(near-depth)<=span&&Math.Abs(far-depth)<=span)
                    Support=new PeerSupport(y,depth,near,far);
            }catch(FormatException){}catch(OverflowException){}
        }
        // Confirm the report against a separate, current nest projection.
        // Never infer a new support from the inNest flag alone.
        internal PeerSupport VerifiedSupport(NeighbourHabitat nest,long now,WireScene mesh=null){
            if(!HasSupportReport||Support==null||Hollow||Body.IsEmpty||nest==null||!nest.BehindRails||
                nest.Opacity<=0||now<nest.PublishedMs||now-nest.PublishedMs>3000||
                now<PublishedMs||now-PublishedMs>3000||Math.Abs(Support.Depth-nest.DepthPx)>.5)return null;
            if(!Measured||!nest.FrontDepth.HasValue||Support.Far>nest.FrontDepth.Value)return null;
            var trunk=trunkIndex>=0?bodyParts[trunkIndex]:Body;
            var middle=new Point(trunk.X+trunk.Width*.5,trunk.Y+trunk.Height*.5);
            if(!nest.Body.Contains(middle)||!nest.Projection.Contains(middle)||
                Support.Y<nest.Projection.Top||Support.Y>nest.Projection.Bottom||
                Support.Y<Body.Top-2*nest.Scale||Support.Y>Body.Bottom+2*nest.Scale)return null;
            if(mesh!=null){
                long stamp=Milliseconds(mesh.At);
                // The two clocks describe writes, not the age of the
                // underlying pose. Match group 1 against the measured parts.
                if(mesh.Session!=Session||stamp>now||now-stamp>3000||!mesh.PerchY.HasValue||
                    mesh.Outline==null||!ContainsOutline(mesh.Outline.Bounds))return null;
            }
            return Support;
        }
    }
}
