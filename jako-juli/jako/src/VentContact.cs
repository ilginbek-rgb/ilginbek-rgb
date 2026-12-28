using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Both endpoints are UTC milliseconds on the same desktop. Each engine
    // reports only its own run of close observations directed at a peer session.
    internal sealed class VentInterval
    {
        internal readonly string PeerSession;
        internal readonly long From,To;
        internal VentInterval(string peer,long from,long to){PeerSession=peer;From=from;To=to;}
        internal static bool SessionValid(string value){return !String.IsNullOrWhiteSpace(value)&&value.Length<=128;}
        internal object Wire(){return new{peerSession=PeerSession,fromUtcMs=From,toUtcMs=To};}
    }

    internal sealed class VentContact
    {
        internal const int MaxSkewMs=1200,MaxGapMs=1500;
        const double TolerancePixels=2;
        string peerSession,supportSession;
        double supportDepth;
        long start,lastLocal,lastPeer;
        internal VentInterval Local {get;private set;}
        internal long MutualOverlapMs {get;private set;}

        internal void Clear()
        {
            peerSession=null;Local=null;MutualOverlapMs=0;
        }

        internal void Observe(string ownSession,NeighbourHabitat peer,long now,Point3D? vent,EyePose eyes,NeighbourHabitat nest=null)
        {
            if(peer==null||!VentInterval.SessionValid(peer.Session)||peer.Session==ownSession||
                !vent.HasValue||!peer.Vent.HasValue||eyes==null||!(eyes.PixelsPerUnit>0)||
                peer.PublishedMs>now||now-peer.PublishedMs>MaxSkewMs){Clear();return;}
            var mine=eyes.FromDesktop(vent.Value);
            var support=peer.VerifiedSupport(nest,now);
            if(peer.HasSupportReport&&support==null){Clear();return;}
            if(support!=null){
                double z=support.Depth+peer.Vent.Value.Z;
                if(z<support.Far-2||z>support.Near+2){Clear();return;}
            }
            string plane=support==null?null:nest.Session;
            double depth=support==null?0:support.Depth;
            if(plane!=supportSession||depth!=supportDepth)Clear();
            supportSession=plane;supportDepth=depth;
            var other=eyes.FromJuli(peer.Vent.Value,support==null?(peer.Left.Y+peer.Right.Y)*.5:support.Y,depth);
            if(!((mine-other).Length*eyes.PixelsPerUnit<=TolerancePixels)){Clear();return;}

            long observed=peer.PublishedMs;
            if(peerSession==peer.Session&&(now<lastLocal||observed<lastPeer)){Clear();return;}
            if(peerSession!=peer.Session||now-lastLocal>MaxGapMs||observed-lastPeer>MaxGapMs){
                Clear();peerSession=peer.Session;start=lastLocal=now;lastPeer=observed;
            }else if(observed>lastPeer&&now>lastLocal){
                lastPeer=observed;lastLocal=now;
                if(observed>start)Local=new VentInterval(peerSession,start,observed);
            }
            var theirs=peer.Contact;
            MutualOverlapMs=Local!=null&&theirs!=null&&theirs.PeerSession==ownSession?
                Math.Max(0,Math.Min(Local.To,theirs.To)-Math.Max(Local.From,theirs.From)):0;
        }
    }
}
