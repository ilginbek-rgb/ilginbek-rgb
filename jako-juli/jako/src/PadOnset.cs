using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    // Skin deformation from the final local geometry. The pressure stream
    // is read separately, never replaced or driven by these receptors.
    internal sealed class PadOnset
    {
        const int Pads=PlantarAfferents.Pads;
        const double Step=PlantarAfferents.Step;
        internal static double Depth(Point3D mid,int segment){
            if(!SensoryTrace.Finite(mid.X+mid.Y+mid.Z))return double.NaN;
            double radius=segment==0?FootPose.DigitRadius:segment==1?FootPose.MiddleRadius:FootPose.EndRadius;
            // Same radial section as the sole. Beyond a cut, include the
            // distance to the finite end face instead of extending the wood.
            double end=Math.Max(0,Math.Abs(mid.X)-PerchSurface.HalfLength);
            if(end>=radius)return 0;
            if(end>0)mid.X=Math.Sign(mid.X)*PerchSurface.HalfLength;
            double gap=Math.Max(0,PerchSurface.RadialError(mid));
            return Math.Max(0,1-Math.Sqrt(gap*gap+end*end)/radius);
        }
        struct Ending {
            double tissue,reference;
            internal double Held;
            internal StretchChannel Path;
            internal void Start(double level){tissue=reference=level;}
            internal void Advance(long tick){
                PlantarAfferents.Deform(Held,ref tissue,ref reference,true);
                Path.Advance(12*(tissue-reference),tick);
            }
        }
        internal struct Onset {
            internal double ClearAt,ObservedAt;
            internal double? LoadedAt;
            internal long Emissions,Arrivals,Relays;
            internal int Mask;
        }
        internal struct Pair {
            internal Onset Left,Right;
            internal double Earliest {get{return Right.ClearAt-Left.ObservedAt;}}
            internal double Latest {get{return Right.ObservedAt-Left.ClearAt;}}
            internal double At {get{return Math.Max(Left.LoadedAt.Value,Right.LoadedAt.Value);}}
        }
        struct Frame {
            internal bool Armed;
            internal Pair Working;
            internal Pair? Complete;
        }
        readonly double[] levels=new double[Pads];
        readonly Ending[] ends=new Ending[Pads];
        Frame prior,current;
        double origin,at=double.NaN;
        long elapsed;
        internal Pair? Latest {get{return current.Complete;}}
        internal StretchChannel Read(int pad){return ends[pad].Path;}
        internal void Clear(){
            if(double.IsNaN(at))return;
            prior=current=default(Frame);elapsed=0;at=double.NaN;
            Array.Clear(ends,0,ends.Length);
        }
        internal void Observe(double now,Plumage rig,PlantarSense soles){
            if(!soles.Afferents.AtAnchor(now)){Clear();return;}
            rig.HomePads(levels);
            int bearing=(soles.BearingDigits(0)>0?1:0)|(soles.BearingDigits(1)>0?2:0);
            Observe(now,levels,bearing);
        }
        internal void Observe(double now,double[] input,int bearing){
            if(!SensoryTrace.Finite(now)||input==null||input.Length!=Pads||bearing<0||bearing>3){Clear();return;}
            int mask=0;
            for(int i=0;i<Pads;i++){
                if(!(input[i]>=0&&input[i]<=1)){Clear();return;}
                if(input[i]>0)mask|=1<<i;
            }
            if(now<at||now-at>PlantarAfferents.MaxGap+SensoryTrace.TimeTolerance)Clear();
            if(now!=at){
                if(double.IsNaN(at))origin=now;
                long end=(long)Math.Floor((now-origin+SensoryTrace.TimeTolerance)/Step);
                while(elapsed<end){
                    elapsed++;
                    for(int i=0;i<Pads;i++)ends[i].Advance(elapsed);
                }
                prior=current;
            }
            // A same-time correction replaces the observation and the
            // next held drive. It cannot change the completed intervals.
            for(int i=0;i<Pads;i++){
                if(now==origin)ends[i].Start(input[i]);
                ends[i].Held=input[i];
            }
            current=prior;
            if(mask==0&&bearing==0){
                current.Working=default(Pair);current.Armed=true;
                current.Working.Left.ClearAt=current.Working.Right.ClearAt=now;
            }else if(current.Armed){
                const int width=GripMemory.Pads;
                if(!ObserveSide(ref current.Working.Left,now,0,mask&((1<<width)-1),(bearing&1)!=0)||
                    !ObserveSide(ref current.Working.Right,now,width,mask>>width,(bearing&2)!=0))current.Armed=false;
                else if(current.Working.Left.LoadedAt.HasValue&&current.Working.Right.LoadedAt.HasValue){
                    current.Complete=current.Working;current.Armed=false;
                }
            }
            at=now;
        }
        bool ObserveSide(ref Onset side,double now,int offset,int mask,bool bearing){
            if(mask==0){
                if(side.Mask!=0||bearing)return false;
                side.ClearAt=now;return true;
            }
            if(side.LoadedAt.HasValue)return true;
            if(side.Mask==0){
                side.Mask=mask;side.ObservedAt=now;
                for(int i=offset;i<offset+GripMemory.Pads;i++){
                    side.Emissions-=ends[i].Path.Sent;side.Arrivals-=ends[i].Path.Received;
                    side.Relays-=ends[i].Path.Relayed;
                }
            }
            if(bearing){
                side.LoadedAt=now;
                // Include any older pulses which arrived during this
                // interval. The event times do not identify their cause.
                for(int i=offset;i<offset+GripMemory.Pads;i++){
                    side.Emissions+=ends[i].Path.Sent;side.Arrivals+=ends[i].Path.Received;
                    side.Relays+=ends[i].Path.Relayed;
                }
            }
            return true;
        }
    }
}
