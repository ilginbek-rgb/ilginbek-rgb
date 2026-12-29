using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    static class FeedingPose
    {
        public static readonly Point3D Neck=new Point3D(0,.79,.27),Pelvis=new Point3D(0,.32,0);
        // Hook of the upper mandible, measured in the coordinate system of the bundled mesh.
        internal static readonly Point3D Hook=new Point3D(0,.875,.794);
        static readonly Vector3D Right=new Vector3D(1,0,0),Up=new Vector3D(0,1,0);
        internal static Matrix3D HeadTransform(BirdMotion motion)
        {
            var neck=Matrix3D.Identity;
            neck.RotateAt(new Quaternion(Right,motion.HeadTilt),Neck);
            neck.RotateAt(new Quaternion(new Vector3D(0,0,1),motion.HeadRoll),Neck);
            neck.RotateAt(new Quaternion(Up,motion.HeadTurn),Neck);
            neck.Translate(new Vector3D(0,0,motion.HeadReach));
            return neck;
        }
        internal static Point3D LocalTip(BirdMotion motion)
        {
            return HeadTransform(motion).Transform(Hook);
        }
        // Estimate how far a forward bend about the pelvis would draw
        // the hips behind the planted feet. Share larger bends with the
        // hip joints. Use the actual angle even after the activity changes.
        static Point3D PitchPivot(BirdMotion motion,double pitch)
        {
            double support=motion.HipSupport;
            var lever=FootPose.HipCentre-Pelvis;
            if(motion.StanceLoad>0&&pitch>0){
                double rad=pitch*Math.PI/180;
                double back=lever.Z*(1-Math.Cos(rad))-lever.Y*Math.Sin(rad);
                // Reserve half a link for rearward travel, easing into
                // that limit over one proximal pad radius. The remaining
                // travel approaches the limit without reversing direction.
                const double pad=FootPose.DigitRadius,limit=.5*FootPose.LegLink;
                double extra=back-(limit-pad);
                if(extra>0){
                    double relief=extra*(1-pad/Math.Sqrt(pad*pad+extra*extra));
                    support+=(1-support)*motion.StanceLoad*relief/back;
                }
            }
            return Pelvis+lever*support;
        }
        internal static Matrix3D TrunkTransform(BirdMotion motion)
        {
            var body=Matrix3D.Identity;
            var pivot=PitchPivot(motion,motion.Pitch);
            body.RotateAt(new Quaternion(Right,motion.Pitch),pivot);
            body.RotateAt(new Quaternion(new Vector3D(0,0,1),motion.Lean),Pelvis);
            body.Rotate(new Quaternion(Up,motion.Yaw));
            // The room path carries the pelvis horizontally. Pitch around
            // the hips for reach in height and depth, but don't add a second
            // lateral translation when the bird turns toward a new support.
            double x=motion.X+motion.BodyLead;
            if(motion.Crossing&&motion.HipSupport>0)x-=body.Transform(Pelvis).X;
            body.Translate(new Vector3D(x,motion.Height,PerchSurface.CentreZ(motion.X)+motion.DepthShift));
            return body;
        }
        // A banked support can leave the lower palm out of reach even
        // after the trunk has pitched around the hips. Intersect the two
        // reach spheres with the vertical through the trunk, preserving
        // the grip positions and the horizontal path. Ease into extension
        // over one pad thickness so the hock need not snap straight.
        static Matrix3D SupportedTrunk(BirdMotion motion)
        {
            var body=TrunkTransform(motion);
            if(!motion.Crossing||motion.HipSupport<=0)return body;
            const double span=2*FootPose.LegLink,soft=FootPose.TipPad;
            double excess=-soft;
            for(int i=0;i<2;i++){
                var delta=body.Transform(FootPose.Hip(i))-motion.Feet[i].Palm;
                double available=span*span-delta.X*delta.X-delta.Z*delta.Z;
                excess=Math.Max(excess,delta.Y-Math.Sqrt(Math.Max(0,available)));
            }
            // This approaches the required drop from above, leaving
            // some flexion. An implausibly steep surface cannot pull the
            // trunk down by more than the radius of a proximal pad.
            double lower=(excess+soft)*(excess+soft)/(excess+2*soft);
            body.OffsetY-=Math.Min(lower,FootPose.DigitRadius*motion.HipSupport);
            return body;
        }
        // The feet follow the actual bark. Only the trunk can lag behind a
        // change of height, within the travel available at BOTH hocks.
        static double LegTravel(BirdMotion motion,Matrix3D body,double amount)
        {
            const double reach=2*FootPose.LegLink-.5*FootPose.TipPad;
            for(int i=0;i<2;i++){
                var gap=body.Transform(FootPose.Hip(i))-motion.Feet[i].Palm;
                if(amount<0)amount=Math.Max(amount,Math.Min(0,FootPose.DigitRadius-gap.Y));
                else{
                    double vertical=Math.Sqrt(Math.Max(0,reach*reach-gap.X*gap.X-gap.Z*gap.Z));
                    amount=Math.Min(amount,Math.Max(0,vertical-gap.Y));
                }
            }
            return amount;
        }
        internal static double LegTravel(BirdMotion motion,double amount)
        {
            return LegTravel(motion,SupportedTrunk(motion),amount);
        }
        internal static Matrix3D BodyTransform(BirdMotion motion)
        {
            var body=SupportedTrunk(motion);
            // Pitch and bank can still change in the cervical integrator.
            if(motion.SupportDeflection!=0)body.OffsetY+=LegTravel(motion,body,motion.SupportDeflection);
            return body;
        }
        internal static Point3D Tip(BirdMotion motion){return BodyTransform(motion).Transform(LocalTip(motion));}
        static double Cycles(Bird bird,double age,bool afterTick=false)
        {
            double onset=bird.Time-bird.Elapsed-(afterTick?1:0);
            double offset=.5+.5*Math.Sin(onset*.71+bird.Traits.Retention*11);
            double period=bird.Action==Act.Iciyor?2.45+.40*offset:3.05+.68*offset;
            return age/period+.022*(Math.Sin(age*2.1+offset)-Math.Sin(offset));
        }
        // The life tick transfers only a mouthful whose pickup falls inside that second.
        public static double Mouthful(Bird bird,double start)
        {
            double end=bird.Duration==0?start+1:Math.Min(start+1,bird.Duration-.35);
            if(end<=start)return 0;
            double pickup=bird.Action==Act.Iciyor?.48:.40;
            return Math.Floor(Cycles(bird,end,true)-pickup)>Math.Floor(Cycles(bird,start,true)-pickup)
                ?(bird.Action==Act.Iciyor?.35:.22)*(1-.55*bird.Vitals.Illness):0;
        }
        public static void Sample(Bird bird,BirdMotion m)
        {
            bool drinking=bird.Action==Act.Iciyor;var target=PerchFurniture.Contents(bird,drinking);
            if(drinking&&bird.DrinkingAway){
                var liquid=bird.Room.WaterAim(m);
                if(!liquid.HasValue)return;
                target=liquid.Value;
            }
            double age=bird.Elapsed+bird.ObservedFraction,cycle=Cycles(bird,age),phase=cycle-Math.Floor(cycle);
            double envelope=AviaryGeometry.Smooth(0,.40,age);
            if(bird.Duration>0)envelope*=1-AviaryGeometry.Smooth(bird.Duration-.45,bird.Duration,age);
            double up=drinking?.72:.62,hold=drinking?.49:.41;
            m.Dip=AviaryGeometry.Smooth(.03,.31,phase)*(1-AviaryGeometry.Smooth(hold,up,phase))*envelope;
            double swallow=AviaryGeometry.Smooth(up-.06,up+.05,phase)*(1-AviaryGeometry.Smooth(up+.07,up+.18,phase));
            double pick=AviaryGeometry.Smooth(.19,.32,phase)*(1-AviaryGeometry.Smooth(.36,.43,phase));
            double crush=AviaryGeometry.Smooth(.52,.62,phase)*(1-AviaryGeometry.Smooth(.88,.96,phase));
            m.Gape=envelope*(drinking?m.Dip*(2+3*Math.Pow(Math.Sin(age*10),2)):8*pick+crush*(2+7*Math.Pow(Math.Sin(age*13),2)));
            m.Carry=drinking?0:envelope*AviaryGeometry.Smooth(.38,.43,phase)*(1-AviaryGeometry.Smooth(.72,.93,phase));
            double dx=target.X-m.X,dz=target.Z-PerchSurface.CentreZ(m.X);
            if(!drinking){
                double knot=Math.Floor(cycle)+Math.Floor(bird.Time-bird.Elapsed);
                // Preserve both pickup sites. Move the aim between them
                // while the hook is clear of the food, without a step at the cycle boundary.
                double blend=AviaryGeometry.Smooth(up,1,phase);
                dx+=.038*AviaryGeometry.Mix(Math.Sin(knot*2.36),Math.Sin((knot+1)*2.36),blend);
                dz+=.028*AviaryGeometry.Mix(Math.Sin(knot*1.72),Math.Sin((knot+1)*1.72),blend);
            }
            double aim=Math.Atan2(dx,dz)*180/Math.PI;
            if(drinking&&bird.DrinkingAway){
                double clearance=bird.Room.OpeningAlignment(aim);
                m.Dip*=clearance;m.Gape*=clearance;
            }
            m.Yaw=AviaryGeometry.Mix(m.Yaw,aim,envelope);
            m.HeadTurn=(drinking?1.8:5.2)*Math.Sin(age*3.1)*(1-m.Dip)*envelope;
            m.HeadRoll=(drinking?0:3.4*Math.Sin(age*2.1)*crush)*(1-m.Dip);
            // Invert the body pitch first. The neck then bends and extends toward the actual liquid or grain height.
            double endPitch=drinking?38:36,rad=endPitch*Math.PI/180;
            var pivot=PitchPivot(m,endPitch);
            double y=target.Y-m.Height-pivot.Y,z=Math.Sqrt(dx*dx+dz*dz)-pivot.Z;
            double localY=pivot.Y+y*Math.Cos(rad)+z*Math.Sin(rad)-Neck.Y;
            double localZ=pivot.Z-y*Math.Sin(rad)+z*Math.Cos(rad)-Neck.Z;
            double hy=Hook.Y-Neck.Y,hz=Hook.Z-Neck.Z;
            double bend=Math.Acos(Math.Max(-1,Math.Min(1,localY/Math.Sqrt(hy*hy+hz*hz))))-Math.Atan2(hz,hy);
            double reach=localZ-hy*Math.Sin(bend)-hz*Math.Cos(bend);
            double idlePitch=drinking?12:9;
            m.Pitch=AviaryGeometry.Mix(m.Pitch,AviaryGeometry.Mix(idlePitch-3*swallow,endPitch,m.Dip),envelope);
            m.HeadTilt=AviaryGeometry.Mix(drinking?-7-12*swallow:-4-4*swallow,bend*180/Math.PI,m.Dip)*envelope;
            m.HeadReach=m.Dip*reach;
            m.Tail-=m.Dip*(drinking?7:9);
        }
    }
}
