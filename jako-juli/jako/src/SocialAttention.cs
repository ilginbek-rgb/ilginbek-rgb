using System;

namespace Tunek
{
    // Both targets can be present at once. Looking costs other opportunities, so continuing
    // to attend to the same target gradually reduces its relative salience.
    internal sealed class SocialAttention
    {
        bool person,hadFace,hadPeer;
        double last=-1000,next,faceX,faceY,faceSize,faceMotion,personDwell,peerDwell,lastAlert;
        internal bool Peer(Bird b){return b.ScreenBird&&(!b.PersonSeen||!person);}
        internal void Clear(){last=-1000;next=faceMotion=personDwell=peerDwell=lastAlert=0;person=hadFace=hadPeer=false;}
        internal void Sample(Bird b)
        {
            double now=b.Time+b.Fraction;
            bool newFace=b.PersonSeen&&!hadFace,newPeer=b.ScreenBird&&!hadPeer;
            if(now<=last&&!newFace&&!newPeer&&hadFace==b.PersonSeen&&hadPeer==b.ScreenBird)return;
            double dt=Math.Max(0,Math.Min(2,now-last));last=now;
            double size=Math.Sqrt(Math.Max(0,b.FaceArea));
            double change=Math.Abs(b.FaceX-faceX)+Math.Abs(b.FaceY-faceY)+2*Math.Abs(size-faceSize);
            faceMotion=Math.Max(faceMotion*Math.Exp(-dt/2.5),b.PersonSeen?Life.Unit(newFace?1:change*3):0);
            faceX=b.FaceX;faceY=b.FaceY;faceSize=size;
            hadFace=b.PersonSeen;hadPeer=b.ScreenBird;
            if(!hadPeer||!hadFace){person=hadFace;personDwell=peerDwell=next=0;return;}
            double retain=Math.Exp(-dt/6.0);
            personDwell=personDwell*retain+(person?1-retain:0);
            peerDwell=peerDwell*retain+(person?0:1-retain);
            double alert=b.Attention.Alert(now);
            bool surprise=alert>.5&&lastAlert<.35;lastAlert=alert;
            if(now<next&&!newFace&&!newPeer&&!surprise&&change<.24)return;
            var flock=b.Attention.Flock;
            var orient=MotorPool.Alternatives(b,2);
            orient.Project(0,faceMotion);orient.Project(0,b.PersonTrust);
            if(b.VisiblePerson!=null)orient.Project(0,b.VisiblePerson.ResponseBias());
            orient.Project(0,b.Attention.PersonSoundInterest(b,now));orient.Project(0,personDwell,-1);
            orient.Project(1,flock.Interest);orient.Project(1,flock.Familiarity);
            orient.Project(1,Math.Max(flock.CallValue,flock.ApproachValue));orient.Project(1,peerDwell,-1);
            int fired=orient.Recruit(b);if(fired>=0)person=fired==0;
            next=now+1.6+Life.Roll(b)*3.5;
        }
    }
}
