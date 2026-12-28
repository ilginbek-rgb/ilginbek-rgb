using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Interpolate rotations around the cervical pivot. A linear blend of transformed positions
    // shortens the radius of the halfway ring and pinches the nape during a large turn.
    internal sealed class NeckBend
    {
        const int Steps=32;
        readonly Matrix3D[] rings=new Matrix3D[Steps+1];
        Quaternion last=Quaternion.Identity;
        double mantle,velocity;
        public double Mantle {get{return mantle;}}
        double lastTime=Double.NaN;
        // Passive compliance of the contour feathers. The driver is the existing
        // skin displacement, never an action name, random draw or prerecorded pose.
        internal void Load(double lift,double now){
            if(Double.IsNaN(now)||Double.IsInfinity(now)||now<=lastTime)return;
            if(Double.IsNaN(lastTime)){lastTime=now;mantle=lift;return;}
            double dt=now-lastTime;lastTime=now;
            const double rate=32;
            double old=mantle-lift,v=velocity+rate*old,decay=Math.Exp(-rate*dt);
            mantle=lift+(old+v*dt)*decay;velocity=(velocity-rate*v*dt)*decay;
        }
        static Quaternion Rotation(Matrix3D m){
            double trace=m.M11+m.M22+m.M33;
            if(trace>0){
                double s=2*Math.Sqrt(1+trace);
                return new Quaternion((m.M23-m.M32)/s,(m.M31-m.M13)/s,(m.M12-m.M21)/s,s/4);
            }
            if(m.M11>=m.M22&&m.M11>=m.M33){
                double s=2*Math.Sqrt(1+m.M11-m.M22-m.M33);
                return new Quaternion(s/4,(m.M12+m.M21)/s,(m.M13+m.M31)/s,(m.M23-m.M32)/s);
            }
            if(m.M22>=m.M33){
                double s=2*Math.Sqrt(1+m.M22-m.M11-m.M33);
                return new Quaternion((m.M12+m.M21)/s,s/4,(m.M23+m.M32)/s,(m.M31-m.M13)/s);
            }
            double z=2*Math.Sqrt(1+m.M33-m.M11-m.M22);
            return new Quaternion((m.M13+m.M31)/z,(m.M23+m.M32)/z,z/4,(m.M12-m.M21)/z);
        }
        public void Update(Matrix3D head)
        {
            var pivot=FeedingPose.Neck;var reach=head.Transform(pivot)-pivot;
            var rotation=Rotation(head);rotation.Normalize();
            if(rotation.X*last.X+rotation.Y*last.Y+rotation.Z*last.Z+rotation.W*last.W<0)
                rotation=new Quaternion(-rotation.X,-rotation.Y,-rotation.Z,-rotation.W);
            last=rotation;
            rings[0]=Matrix3D.Identity;rings[Steps]=head;
            for(int i=1;i<Steps;i++){
                double fraction=i/(double)Steps;var ring=Matrix3D.Identity;
                ring.RotateAt(Quaternion.Slerp(Quaternion.Identity,rotation,fraction,false),pivot);
                // Smooth attachment at the shoulder and skull. No slipping at the ends.
                ring.Translate(reach*(fraction*fraction*(3-2*fraction)));rings[i]=ring;
            }
        }
        public void Deform(Point3D point,Vector3D normal,double weight,out Point3D result,out Vector3D direction)
        {
            double at=weight*Steps;int lo=Math.Min(Steps-1,(int)at);double fraction=at-lo;
            var a=rings[lo];var b=rings[lo+1];
            var p=a.Transform(point);var n=a.Transform(normal);
            result=p+fraction*(b.Transform(point)-p);direction=n+fraction*(b.Transform(normal)-n);
            if(weight<=0||weight>=1)return;
            // Change of ring spacing along the local neck axis. The compressed
            // side overlaps more, the stretched side lies flat. Use the deformed
            // normal so the feather relief follows the surface through a turn.
            var up=new Vector3D(0,1,0);
            var axis=a.Transform(up)*(1-fraction)+b.Transform(up)*fraction;
            var d0=b.Transform(point)-rings[Math.Max(0,lo-1)].Transform(point);
            var d1=rings[Math.Min(Steps,lo+2)].Transform(point)-p;
            var change=(d0*(1-fraction)+d1*fraction)*(.5*Steps);
            double compression=-Vector3D.DotProduct(change,axis);
            double blend=4*weight*(1-weight);
            double overlap=.011*blend*blend*Math.Tanh(compression*1.6);
            result+=overlap*direction;
            double slope=Vector3D.DotProduct(change,direction);
            direction-=axis*(.48*blend*Math.Tanh(slope));
            if(direction.LengthSquared>1e-12)direction.Normalize();
        }
    }
}
