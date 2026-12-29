using System;
using System.Collections.Generic;
using System.Windows;

namespace Tunek
{
    // One point of support for the peer animal. Furniture stays in the
    // original plane even when both share one P3D1 vertex buffer.
    internal class PeerPlane
    {
        internal readonly double Y,Depth;
        internal PeerPlane(double y,double depth){Y=y;Depth=depth;}
    }

    internal sealed class PeerSupport:PeerPlane
    {
        internal readonly double Near,Far;
        internal PeerSupport(double y,double depth,double near,double far):base(y,depth){
            Near=near;Far=far;
        }
    }

    internal sealed partial class NeighbourHabitat
    {
        internal bool HasSupportReport;
        internal PeerSupport Support;
        internal double? FrontDepth;
        internal bool NeedsMeshStamp;
        bool declaresMesh;
        long? drawnStamp;
        PeerPlane drawnPlane;

        // A missing plane and an explicit JSON null mean different things.
        // Set the stamp only after the entire inner record has been checked.
        void ReadMeshStamp(IDictionary<string,object> data){
            declaresMesh=data.ContainsKey("drawnMesh");
            NeedsMeshStamp=declaresMesh||data.ContainsKey("support")||
                (data.ContainsKey("inNest")&&true.Equals(data["inNest"]));
            try{
                var map=Fields(data,"drawnMesh");
                if(map==null||!map.ContainsKey("support"))return;
                double stamp=Number(map,"utcMs");
                if(!(stamp>=0&&stamp<=PublishedMs&&stamp==Math.Floor(stamp)))return;
                if(map["support"]!=null){
                    var point=Fields(map,"support");
                    double y=Number(point,"y"),depth=Number(point,"depthPx");
                    if(!(Math.Abs(y)<=131072&&depth<0&&depth>=-4096))return;
                    drawnPlane=new PeerPlane(y,depth);
                }
                drawnStamp=(long)stamp;
            }catch(FormatException){}catch(OverflowException){}
        }

        // The marker names the entire binary file, including the perch
        // and bowls. An unreadable marker must not look like a legacy
        // report that never advertised a file time.
        internal bool AcceptsMeshTime(DateTime at){
            return !declaresMesh||drawnStamp==Milliseconds(at);
        }

        internal bool FreshMeshNotice(DateTime now){
            long time=Milliseconds(now);
            return drawnStamp.HasValue&&time>=PublishedMs&&time-drawnStamp.Value<=3000;
        }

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
                ReadMeshStamp(data);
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
        // Contact measurements refer to the outer support and absolute
        // body extent. A mesh marker cannot grant or extend a contact.
        internal PeerSupport VerifiedSupport(NeighbourHabitat nest,long now){
            if(!HasSupportReport||Support==null||!Inside(nest,now,Support)||
                Support.Far>nest.FrontDepth.Value)return null;
            return Support;
        }

        // Visual measurements refer to the support of this exact P3D1 file.
        // Neither the current inNest flag nor the outer support can move it.
        internal PeerPlane VerifiedSupport(NeighbourHabitat nest,long now,WireScene mesh){
            if(mesh==null||!drawnStamp.HasValue||mesh.Session!=Session||!mesh.PerchY.HasValue||
                drawnStamp.Value!=Milliseconds(mesh.At)||drawnStamp.Value>now||now-drawnStamp.Value>3000||
                PublishedMs>now||now-PublishedMs>3000)return null;
            if(drawnPlane==null)return new PeerPlane(mesh.PerchY.Value,0);
            if(!Inside(nest,now,drawnPlane)||mesh.Outline==null||!MatchesParts(mesh))return null;
            return drawnPlane;
        }

        bool Inside(NeighbourHabitat nest,long now,PeerPlane plane){
            if(!Measured||Hollow||Body.IsEmpty||nest==null||!nest.BehindRails||
                !nest.FrontDepth.HasValue||nest.Opacity<=0||now<nest.PublishedMs||now-nest.PublishedMs>3000||
                now<PublishedMs||now-PublishedMs>3000||Math.Abs(plane.Depth-nest.DepthPx)>.5)return false;
            var trunk=trunkIndex>=0?bodyParts[trunkIndex]:Body;
            var middle=new Point(trunk.X+trunk.Width*.5,trunk.Y+trunk.Height*.5);
            return nest.Body.Contains(middle)&&nest.Projection.Contains(middle)&&
                plane.Y>=nest.Projection.Top&&plane.Y<=nest.Projection.Bottom&&
                plane.Y>=Body.Top-2*nest.Scale&&plane.Y<=Body.Bottom+2*nest.Scale;
        }
        bool MatchesParts(WireScene mesh){
            // The outer box can stay fixed as the head crosses the frame.
            // Named packets also need area at the trunk and each cranial
            // region. Anonymous v1 packets only specify the overall extent.
            uint mask=trunkIndex<0?0:cranialMask|(1u<<trunkIndex);
            return PeerPose.Matches(mesh,this,bodyParts,mask);
        }
    }
}
