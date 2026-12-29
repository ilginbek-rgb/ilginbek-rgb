using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // One row of the final rigid transform and the bill tip in trunk
    // coordinates. The lower jaw and the bowl do not define either frame.
    internal struct BillPosture
    {
        internal readonly Vector3D Vertical,Lever;
        internal readonly double BaseY;
        internal BillPosture(Matrix3D trunk,Point3D localHook){
            Vertical=new Vector3D(trunk.M12,trunk.M22,trunk.M32);
            Lever=localHook-FeedingPose.Pelvis;
            BaseY=trunk.Transform(FeedingPose.Pelvis).Y;
        }
        internal double Height {get{return BaseY+Vector3D.DotProduct(Vertical,Lever);}}
        internal bool Valid {
            get{return SensoryTrace.Finite(Height)&&Math.Abs(Vertical.LengthSquared-1)<1e-8;}
        }
        internal double Inclination {
            get{return Math.Asin(Math.Max(-1,Math.Min(1,Vertical.Z)))*180/Math.PI;}
        }
    }

    // One observation per completed overlap / clear / overlap sequence.
    // No motor phase, target, contact schedule or food label is available.
    internal struct BillLift
    {
        BillPosture low,high;
        bool tracking,clear;
        internal int Count {get;private set;}
        internal double Rise {get;private set;}
        internal double Base {get;private set;}
        internal double Rotation {get;private set;}
        internal double Neck {get;private set;}
        internal double Angle {get;private set;}
        internal double Expected {get;private set;}
        internal double? Error {get;private set;}
        Vector3D meanParts;
        internal Vector3D? PartError {get;private set;}
        // Opposite errors can cancel at the hook. Report the smaller of
        // their positive and negative sums in the same units as tip height.
        internal double? Cancelled {
            get{
                if(!PartError.HasValue)return null;
                var e=PartError.Value;
                return Math.Min(Math.Max(e.X,0)+Math.Max(e.Y,0)+Math.Max(e.Z,0),
                    Math.Max(-e.X,0)+Math.Max(-e.Y,0)+Math.Max(-e.Z,0));
            }
        }

        void Finish(){
            // The product rule with endpoint means is exact even if
            // orientation and neck displacement change in the same frame.
            Base=high.BaseY-low.BaseY;
            Rotation=.5*Vector3D.DotProduct(high.Vertical-low.Vertical,high.Lever+low.Lever);
            Neck=.5*Vector3D.DotProduct(high.Vertical+low.Vertical,high.Lever-low.Lever);
            Angle=high.Inclination-low.Inclination;
            Rise=high.Height-low.Height;
            // Evaluate the old estimate first. More frames in the same
            // run can refine the extrema but cannot add training examples.
            var parts=new Vector3D(Base,Rotation,Neck);
            if(Count>0){
                Error=Rise-Expected;
                PartError=parts-meanParts;
            }
            if(Count<int.MaxValue)Count++;
            Expected+=(Rise-Expected)/Count;
            meanParts+=(parts-meanParts)/Count;
        }
        internal void Observe(bool? before,bool? hit,bool replaced,BillPosture? posture){
            if(!posture.HasValue||!posture.Value.Valid||!before.HasValue||!hit.HasValue){
                this=new BillLift();return;
            }
            // The body frame survives a change of fill. Two positive
            // endpoints still bound the same sampled run, with no claim
            // of continuous contact or of the same piece between them.
            if(replaced&&(before!=true||hit!=true)){
                tracking=clear=false;
                return;
            }
            var p=posture.Value;
            if(hit==true){
                if(before==false){
                    if(tracking&&clear)Finish();
                    low=p;tracking=true;clear=false;
                }else if(tracking&&p.Height<low.Height)low=p;
            }else if(tracking){
                if(!clear||p.Height>high.Height)high=p;
                clear=true;
            }
        }
    }
}
