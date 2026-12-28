using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // One map for each leading foot. Four proximal pads at first loading
    // predict the settled pattern of all 24 pads. No coordinates or goals.
    public sealed class LandingTouch
    {
        public sealed class LandingField
        {
            public long Samples;
            public double Flexion;
            public double[] Initial=new double[4],Settled=new double[24];
            public LandingUpdate Update;
        }
        public List<LandingField> Fields=new List<LandingField>();
        public long Contacts,Closures;
        public LandingPressure Pressure;
        public double[] Sensitivity=new double[4];

        // Different sampling times catch different degrees of toe flexion.
        // Learn its contribution only from the same foot closing in place.
        double Distance(LandingField field,double[] initial,double flexion){
            double sum=0;
            for(int i=0;i<4;i++){
                double d=initial[i]-field.Initial[i]-Sensitivity[i]*(flexion-field.Flexion);
                sum+=d*d;
            }
            return sum/4;
        }
        const double Merge=.009*.009;
        internal bool Forecast(double[] initial,double flexion,double[] expected,out LandingField familiar,
                               LandingRevision revision=null){
            if(revision!=null)revision.Clear();
            Array.Clear(expected,0,24);
            const double range=.025*.025;
            double mass=0,best=range;
            var match=new GripMatch<LandingField>(Merge);
            foreach(var field in Fields){
                double distance=Distance(field,initial,flexion);
                best=Math.Min(best,distance);
                match.Consider(field,distance);
            }
            familiar=match.Unique;
            if(best>=range)return false;
            // The nearest distance still gates recall. Outside
            // the familiar region subtract only the excess distance before
            // normalizing. Two marginal matches can otherwise divide by
            // almost zero and trade the entire load for a tiny cue change.
            double shift=Math.Max(0,best-Merge);
            foreach(var field in Fields){
                double distance=Distance(field,initial,flexion);
                if(revision!=null&&distance<Merge){
                    // Keep close rivals, fading to zero at twice the best
                    // squared distance and at the edge of the local field.
                    // The floor matches GripMatch's tolerance at the centre.
                    // Use the same 32-pair horizon as LandingUpdate.Learn.
                    double local=1-distance/Merge;
                    double relative=Life.Unit(2-distance/Math.Max(best,Merge*1e-12));
                    double support=field.Update==null?1:Math.Min(32,field.Update.Pairs);
                    if(relative>0)revision.Include(field,local*local*support*relative*relative);
                }
                double near=1-(distance-shift)/range;
                if(near<=0)continue;
                double weight=near*near*near*Math.Min(8,field.Samples);
                mass+=weight;
                for(int i=0;i<24;i++)expected[i]+=weight*field.Settled[i];
            }
            if(!(mass>0))return false;
            for(int i=0;i<24;i++)expected[i]=Life.Unit(expected[i]/mass);
            return true;
        }
        internal double? Learn(double[] initial,double flexion,double[] settled,double[] change,
                               LandingRevision revision,double[] expected,PressureTrial pressure){
            var match=new GripMatch<LandingField>(Merge);
            foreach(var field in Fields)match.Consider(field,Distance(field,initial,flexion));
            // A closure belongs to one recorded landing. Keep the error on
            // a tie, without crediting a field or orphaning a closure.
            bool closed;
            var error=pressure.Finish(this,out closed,!match.Ambiguous);
            if(match.Ambiguous||Contacts==long.MaxValue)return error;
            var nearest=match.Unique;
            if(nearest==null){nearest=new LandingField();Fields.Add(nearest);}
            else revision.Learn(nearest,expected,settled);
            double rate=1.0/(1+Math.Min(15,nearest.Samples));
            for(int i=0;i<4;i++)nearest.Initial[i]+=rate*(initial[i]-nearest.Initial[i]);
            nearest.Flexion+=rate*(flexion-nearest.Flexion);
            for(int i=0;i<24;i++)nearest.Settled[i]+=rate*(settled[i]-nearest.Settled[i]);
            nearest.Samples++;Contacts++;
            if(!closed)return error;
            double gain=1.0/(1+Math.Min(31,Closures));
            for(int i=0;i<4;i++)Sensitivity[i]+=gain*(change[i]-Sensitivity[i]);
            Closures++;
            return error;
        }
        static bool Signals(double[] values,int count){
            return values!=null&&values.Length==count&&values.All(v=>v>=0&&v<=1);
        }
        internal bool Valid(){
            if(Fields==null||Closures<0||Closures>Contacts||Sensitivity==null||Sensitivity.Length!=4||
                Pressure!=null&&!Pressure.Valid(Closures)||
                !Sensitivity.All(x=>Math.Abs(x)<=1&&(Closures>0||x==0)))return false;
            long left=Contacts;
            foreach(var f in Fields){
                if(f==null||f.Samples<=0||f.Samples>left||!(f.Flexion>=.2&&f.Flexion<=.95)||
                    f.Update!=null&&!f.Update.Valid(f.Samples)||
                    !Signals(f.Initial,4)||!Signals(f.Settled,24)||f.Initial.Sum()<=0||
                    f.Settled.Take(12).Sum()<=0||f.Settled.Skip(12).Sum()<=0)return false;
                left-=f.Samples;
            }
            return left==0;
        }
    }

    // Transient registration of a loaded palm. Nothing about the support
    // is passed to the pressure predictors or persisted with their weights.
    internal struct LandingSupport
    {
        readonly bool remote;
        readonly Point3D origin;
        readonly double slope,left,right;
        internal LandingSupport(FootPose foot){
            remote=foot.RemoteWeight>=.99;
            origin=remote?Along(foot):foot.Palm;
            slope=foot.RemoteSlope;
            left=remote?Span(foot,0):0;
            right=remote?Span(foot,1):0;
        }
        static double Span(FootPose foot,int side){
            // Front and rear digits on each side share their lateral reach.
            // Stop at the last soft joint and at the cut end of the wood.
            double tip=foot.Toe(side,FootPose.LastJoint).X,palm=foot.Palm.X;
            return Math.Max(0,side==0?palm-Math.Max(tip,foot.RemoteLeft):
                Math.Min(tip,foot.RemoteRight)-palm);
        }
        static Point3D Along(FootPose foot){
            // Signed distances along the same projected cylinder from the
            // local reference and both ends. All three are translation-free.
            double scale=Math.Sqrt(1+foot.RemoteSlope*foot.RemoteSlope);
            return new Point3D(scale*(foot.X-foot.RemoteX),scale*(foot.X-foot.RemoteLeft),
                scale*(foot.X-foot.RemoteRight));
        }
        internal static bool Bearing(FootPose foot,double[] signals,int offset){
            double sum=0;
            for(int i=offset;i<offset+GripMemory.Pads;i++){
                double signal=signals[i];
                if(!(signal>=0&&signal<=foot.Load*(1+1e-8)))return false;
                sum+=signal;
            }
            return sum>0;
        }
        internal bool Holds(FootPose foot,double[] signals,int offset){
            if(foot.Lift!=0||remote!=(foot.RemoteWeight>=.99)||!Bearing(foot,signals,offset))return false;
            if(!remote)return (foot.Palm-origin).Length<=FootPose.DigitRadius;
            // Along loses the sign of the inclination. Compare the rise
            // relative to the palm over the shared part of the toe fan,
            // always against the initial load, not the preceding frame.
            if(foot.RemoteSlope!=slope){
                double reach=Math.Max(Math.Min(left,Span(foot,0)),Math.Min(right,Span(foot,1)));
                if(!(reach*Math.Abs(foot.RemoteSlope-slope)<FootPose.TipPad))return false;
            }
            var delta=Along(foot)-origin;
            // A revised endpoint alone does not demonstrate a slip. The
            // median requires two references to agree on its direction.
            double middle=Math.Max(Math.Min(delta.X,delta.Y),Math.Min(Math.Max(delta.X,delta.Y),delta.Z));
            return Math.Abs(middle)<=FootPose.DigitRadius;
        }
    }

    // Transient only. Once both soles have left their support, a regrip
    // belongs to the landing until both feet have settled, not to a walk.
    internal sealed class LandingTrace
    {
        readonly double[] initial=new double[4],change=new double[4],settled=new double[24],expected=new double[24];
        readonly LandingRevision revision=new LandingRevision();
        readonly PressureTrial pressure=new PressureTrial();
        double? revisedError,closureError;
        double pressureAt;
        bool stable;
        bool airborne,loading,matched,closing,measured;
        int lead=-1;
        double first,flexion,lastFlexion,scoredAt=double.NegativeInfinity,error;
        LandingSupport support;
        internal double? Expected(int pad){return airborne&&matched?(double?)expected[pad]:null;}
        internal double? Revised(int pad){return airborne&&matched&&revision.Active?(double?)revision.Estimate(pad,expected[pad]):null;}
        internal double? RecentError(double now){return now>=scoredAt&&now-scoredAt<=3?(double?)error:null;}
        internal double? RevisedError(double now){return RecentError(now).HasValue?revisedError:null;}
        internal double? ClosingExpected(int pad){return airborne&&stable?pressure.Expected(pad):null;}
        internal double? ClosureError(double now){return RecentError(now).HasValue?closureError:null;}
        internal void Clear(){
            revision.Clear();revisedError=null;
            pressure.Clear();closureError=null;stable=false;
            airborne=loading=matched=closing=measured=false;lead=-1;scoredAt=double.NegativeInfinity;
        }
        static bool Firm(FootPose f){return f.Load>=.001&&f.Load<=1&&f.Lift==0&&f.Grip>=1-1e-8;}
        static bool Reliable(FootPose f){return f.Load>=0&&f.Load<=1&&f.Grip>=0&&f.Grip<=1&&f.Lift>=0;}
        internal const double LastFlexion=.95;
        internal bool TrackingFirst {get{return airborne&&stable&&lead==0;}}
        // Only a previously loaded sole can advance here. The other foot,
        // final score and learning still need their own observed contacts.
        internal void AdvanceGrip(LandingTouch map,FootPose foot,double[] signals,double now){
            if(!stable)return;
            if(foot.Load<.01||foot.Grip<lastFlexion||!support.Holds(foot,signals,lead*GripMemory.Pads)){
                stable=closing=false;pressure.Clear();return;
            }
            if(Firm(foot)){
                if(now>pressureAt)pressure.Capture(signals,foot.Load);
                stable=closing=false;return;
            }
            lastFlexion=foot.Grip;
            if(!closing||foot.Grip>LastFlexion){closing=false;return;}
            double delta=lastFlexion-flexion;
            if(delta>=.10){
                bool usable=false;
                for(int d=0;d<4;d++){
                    double value=signals[lead*12+3*d]/foot.Load;
                    if(!(value>=0&&value<=1+1e-8)){stable=false;break;}
                    if(value>0)usable=true;
                    change[d]=Math.Max(-1,Math.Min(1,(value-initial[d])/delta));
                }
                if(!stable||!usable||now<pressureAt||!measured&&now==pressureAt){
                    pressure.Clear();measured=closing=stable=false;return;
                }
                if(!measured)pressure.Begin(map,lead,initial,flexion,change,matched,expected);
                pressureAt=now;
                measured=true;
            }
        }
        internal bool Observe(LandingTouch[] maps,BirdMotion pose,double[] signals,double now){
            var a=pose.Feet[0];var b=pose.Feet[1];
            if(!Reliable(a)||!Reliable(b)||!SensoryTrace.Finite(now)){Clear();return false;}
            if(a.Load<=0&&b.Load<=0){
                if(a.Lift>FootPose.TipPad&&b.Lift>FootPose.TipPad){Clear();airborne=true;}
                else if(loading)Clear();
                return airborne;
            }
            if(!airborne)return false;
            if(!loading){first=now;loading=true;}
            if(now-first>1.5){Clear();return false;}
            if(stable)AdvanceGrip(maps[lead],pose.Feet[lead],signals,now);
            // Also verify the last interval. A slip can first be visible
            // in the frame that otherwise qualifies as a settled landing.
            if(lead>=0)revision.Observe(pose.Feet[1-lead],signals,maps[lead].Sensitivity,expected);
            if(Firm(a)&&Firm(b)){
                airborne=false;
                if(lead<0)return false;
                for(int k=0;k<24;k++){
                    double v=signals[k]/pose.Feet[k/12].Load;
                    if(!(v>=0&&v<=1+1e-8)){Clear();return false;}
                    settled[k]=Life.Unit(v);
                }
                if(settled.Take(12).Sum()<=0||settled.Skip(12).Sum()<=0){Clear();return false;}
                if(matched){
                    error=0;double revised=0;
                    for(int k=0;k<24;k++){
                        error+=Math.Abs(expected[k]-settled[k])/24;
                        if(revision.Active)revised+=Math.Abs(revision.Estimate(k,expected[k])-settled[k])/24;
                    }
                    revisedError=revision.Active?(double?)revised:null;
                    scoredAt=now;
                }
                // A slope measured during flexion is provisional. Use the
                // same uninterrupted grip for both pressure and sensitivity.
                // The initial contact still predicts the eventual two soles.
                closureError=maps[lead].Learn(initial,flexion,settled,change,revision,expected,pressure);
                revision.Clear();
                return false;
            }
            if(lead==-1){
                int index=a.Load>=b.Load?0:1;var foot=pose.Feet[index];
                // If the initial closing phase was missed, a later corrective
                // release cannot be substituted for an early measurement.
                if(foot.Grip>LastFlexion||foot.Lift!=0){lead=-2;return true;}
                if(foot.Grip<.2||foot.Load<.01)return true;
                if(!LandingSupport.Bearing(foot,signals,index*GripMemory.Pads)){lead=-2;return true;}
                double sum=0;
                for(int d=0;d<4;d++){
                    double v=signals[index*12+3*d]/foot.Load;
                    if(!(v>=0&&v<=1+1e-8)){lead=-2;return true;}
                    initial[d]=Life.Unit(v);sum+=initial[d];
                }
                if(!(sum>0)){lead=-2;return true;}
                lead=index;flexion=lastFlexion=foot.Grip;support=new LandingSupport(foot);closing=true;
                pressureAt=now;stable=true;
                LandingTouch.LandingField familiar;
                matched=maps[lead].Forecast(initial,flexion,expected,out familiar,revision);
                revision.Begin(familiar,1-lead,pose.Feet[1-lead]);
            }
            return true;
        }
    }
}
