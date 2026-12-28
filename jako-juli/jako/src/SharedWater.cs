using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Xml.Serialization;

namespace Tunek
{
    // Only the owner writes the quantity in its own bowl. Until its receipt,
    // a sip is reserved against the advertised quantity and keeps its sequence.
    public sealed class WaterDebit
    {
        [XmlAttribute] public string Owner;
        [XmlAttribute] public int Bowl;
        [XmlAttribute] public double Amount;
        [XmlAttribute] public long Sequence;
    }

    public sealed class WaterLedger
    {
        internal const long Limit=9007199254740991L;
        public long Last;
        public List<WaterDebit> Pending=new List<WaterDebit>();
        [XmlIgnore] internal bool Dirty;
        internal bool Valid(){
            if(Last<0||Last>=Limit||Pending==null||Pending.Count>64)return false;
            long previous=0;
            foreach(var d in Pending){
                if(d==null||String.IsNullOrWhiteSpace(d.Owner)||d.Owner.Length>64||d.Bowl<0||d.Bowl>=64||
                    !(d.Amount>0&&d.Amount<=.35)||d.Sequence<=previous||d.Sequence>Last)return false;
                previous=d.Sequence;
            }
            return true;
        }
        internal void Receipt(NeighbourHabitat peer){
            if(peer==null||peer.Water==null)return;
            var w=peer.Water;
            // A restored backup may predate a receipt the other owner kept.
            Last=Math.Max(Last,w.Receipt);
            Pending.RemoveAll(d=>d.Owner==w.Owner&&d.Sequence<=w.Receipt);
        }
        internal double Available(WaterBowl w){
            if(w==null||Last>=Limit-1||Pending.Count>=64)return 0;
            return Math.Max(0,w.Amount-Pending.Where(d=>d.Owner==w.Owner&&d.Bowl==w.Index).Sum(d=>d.Amount));
        }
        internal double Take(WaterBowl w,double wanted){
            double amount=Math.Min(Available(w),Math.Min(.35,wanted));
            if(!(amount>0))return 0;
            Pending.Add(new WaterDebit{Owner=w.Owner,Bowl=w.Index,Amount=amount,Sequence=++Last});
            Dirty=true;return amount;
        }
        internal object[] Wire(){
            return Pending.Select(d=>(object)new{owner=d.Owner,bowl=d.Bowl,kind="water",amount=d.Amount,seq=d.Sequence}).ToArray();
        }
    }

    internal sealed class WaterBowl
    {
        internal string Owner;
        internal int Index;
        internal double Amount,Radius;
        internal long Receipt;
        internal Point Centre;
        internal Rect Bounds;
        internal bool Matches(WaterBowl b){
            return b!=null&&Owner==b.Owner&&Index==b.Index&&Radius==b.Radius&&(Centre-b.Centre).Length<1&&Bounds==b.Bounds;
        }
    }

    internal sealed partial class NeighbourHabitat
    {
        internal WaterBowl Water;
        static WaterBowl ReadWater(IDictionary<string,object> data,string owner,string self){
            object raw;
            if(owner.Length>64||!data.TryGetValue("tookApplied",out raw))return null;
            var receipts=raw as object[];
            if(receipts==null||receipts.Length>64||!data.TryGetValue("bowls",out raw))return null;
            var bowls=raw as object[];if(bowls==null||bowls.Length>64)return null;
            long receipt=0;
            foreach(var entry in receipts){
                var item=entry as IDictionary<string,object>;if(item==null)return null;
                if(Label(item,"from")!=self)continue;
                double seq=Number(item,"seq");
                if(!(seq>=1&&seq<WaterLedger.Limit&&seq==Math.Floor(seq)))return null;
                receipt=Math.Max(receipt,(long)seq);
            }
            for(int i=0;i<bowls.Length;i++){
                var b=bowls[i] as IDictionary<string,object>;
                if(b==null||Label(b,"kind")!="water"||Label(b,"unit")!="mL")continue;
                var p=new Point(Number(b,"x"),Number(b,"y"));
                double r=Number(b,"radius"),d=Number(b,"depth"),amount=Number(b,"amount");
                if(!(Math.Abs(p.X)<=131072&&Math.Abs(p.Y)<=131072&&r>0&&r<=512&&d>0&&d<=512&&amount>=0&&amount<=1000))continue;
                return new WaterBowl{Owner=owner,Index=i,Receipt=receipt,Amount=amount,Radius=r,Centre=p,Bounds=new Rect(p.X-r,p.Y,2*r,d)};
            }
            return null;
        }
    }

    // Only an exposed liquid surface can give the eyes a destination. The
    // accounting packet alone has no visual position or reach information.
    internal sealed class WaterSurface
    {
        internal WaterBowl Bowl;
        internal string Session;
        internal double X,Y,Z,Radius;
        internal DateTime At;
        internal bool Current(NeighbourHabitat peer,DateTime now){
            if(peer==null||peer.Session!=Session||!Bowl.Matches(peer.Water)||!CareReading.Recent(now,At,8))return false;
            long age=NeighbourHabitat.Milliseconds(now)-peer.PublishedMs;
            return age>=0&&age<=3000;
        }
        internal static WaterSurface Measure(NeighbourHabitat peer,WireScene mesh,SpatialFrame frame){
            if(peer==null||peer.Water==null||frame==null||mesh==null||!frame.HasMesh||
                frame.MeshSession!=peer.Session||frame.MeshAt!=mesh.At||!mesh.Current(peer,frame.At)||
                !mesh.PerchY.HasValue||frame.Eyes==null||frame.Eyes.Closure>=.97||!frame.Current(frame.At)||
                frame.Pixels[13]<4)return null;
            // P3D1 group 6 bounds the aperture for physical contact. Its
            // vertices alone cannot certify a visible drinking surface.
            var bounds=Rect3D.Empty;
            for(int i=0;i<mesh.Group.Length;i++)if(mesh.Group[i]==6){
                var p=mesh.Vertices[i];p.Y-=.30*p.Z;bounds.Union(p);
            }
            if(bounds.IsEmpty)return null;
            var w=peer.Water;double r=.5*Math.Min(bounds.SizeX,bounds.SizeZ);
            double x=bounds.X+.5*bounds.SizeX,y=bounds.Y+.5*bounds.SizeY,z=bounds.Z+.5*bounds.SizeZ;
            if(!(r>.15*w.Radius&&r<=1.05*w.Radius&&Math.Abs(x-w.Centre.X)<.15*w.Radius&&
                 Math.Abs(z)<=w.Radius&&y>=w.Centre.Y-.2*w.Radius&&y<=w.Bounds.Bottom&&bounds.SizeY<=.2*r))return null;
            double level;
            if(!VisibleLevel(frame,mesh.PerchY.Value,x,y,z,r,out level))return null;
            return new WaterSurface{Bowl=w,Session=peer.Session,X=x,Y=level,Z=z,Radius=r,At=mesh.At};
        }
        static bool VisibleLevel(SpatialFrame frame,double perchY,double x,double y,double z,double radius,out double level){
            level=0;
            var eye=frame.Eyes;
            if(!(eye.PixelsPerUnit>0&&Math.Abs(eye.ScreenRight.X)>1e-6))return false;
            var centre=eye.FromJuli(new Point3D(x,y+.30*z,z),perchY);
            const int width=SpatialFrame.W;
            // Use one coherent patch of the final depth buffer. Do not
            // infer liquid from a rim glint or through an occluding body.
            for(int i=Array.IndexOf(frame.Source,(byte)13);i>=0&&i<frame.Source.Length-width-1;
                i=Array.IndexOf(frame.Source,(byte)13,i+1)){
                if(i%width==width-1||frame.Source[i+1]!=13||frame.Source[i+width]!=13||frame.Source[i+width+1]!=13)
                    continue;
                double sum=0;int k=0;
                for(;k<4;k++){
                    int hit=i+(k&1)+(k>>1)*width;
                    double depth=frame.Distance[hit];
                    if(!(depth>.03&&SensoryTrace.Finite(depth)))break;
                    double u=(hit%width+.5-width*.5)/SpatialRetina.Focal;
                    double v=(SpatialFrame.H*.5-hit/width-.5)/SpatialRetina.Focal;
                    var delta=((eye.Forward+u*eye.Right+v*eye.Up)*depth-centre)*eye.PixelsPerUnit;
                    // Inverse of FromJuli: X moves along screen right,
                    // while height and depth use the peer's room axes.
                    double dx=delta.X/eye.ScreenRight.X;
                    double dz=delta.Z-dx*eye.ScreenRight.Z;
                    double dy=dx*eye.ScreenRight.Y-delta.Y;
                    if(!(dx*dx+dz*dz<=.64*radius*radius&&Math.Abs(dy)<=.10*radius+.01))break;
                    sum+=dy;
                }
                if(k==4){level=y+sum*.25;return true;}
            }
            return false;
        }
        internal Vector3D Reach(Point feet,double scale){
            // A point inside the liquid, with space for the hook at the rim.
            double inset=Math.Min(Radius*.55,Math.Max(0,Math.Abs(X-feet.X)-.92*scale));
            return new Vector3D(X+Math.Sign(feet.X-X)*inset-feet.X,feet.Y-Y,Z)/scale;
        }
        internal bool Reachable(Point feet,double scale){
            if(!(scale>0&&SensoryTrace.Finite(scale)))return false;
            var reach=Reach(feet,scale);
            return reach.Length>=.66&&reach.Length<=1.14&&Math.Abs(reach.Y)<.26;
        }
    }

    // Narrow phase for a supported pose. The enclosing rectangle of a
    // metal dish includes the opening, empty space and the water itself.
    internal sealed class WaterRim
    {
        internal Rect Bounds;
        internal Point3D Centre;
        internal double Inner,Outer,Depth;
        internal bool Hit;
        internal void Include(Point3D p){
            double below=Centre.Y-p.Y;
            if(below<=0)return;
            double x=p.X-Centre.X,z=p.Z-Centre.Z,r2=x*x+z*z;
            if(r2<=Outer*Outer&&(r2>=Inner*Inner||below>=Depth))Hit=true;
        }
    }

    internal sealed partial class RoomTravel
    {
        WaterSurface observedWater,drinking;
        internal WaterRim Rim;
        double billHeading=double.NaN;
        internal double OpeningAlignment(double aim){
            if(!AtOtherWater||!SensoryTrace.Finite(billHeading))return 0;
            double radius=drinking.Radius;
            var reach=drinking.Reach(homeFeet+displayed,pixelsPerUnit);
            double halfAngle=Math.Atan2(radius,reach.Length*pixelsPerUnit)*180/Math.PI;
            double error=Math.Abs(Math.IEEERemainder(aim-billHeading,360));
            return 1-AviaryGeometry.Smooth(.45*halfAngle,2.4*halfAngle,error);
        }
        double wetAt=double.NegativeInfinity;
        internal void SeeWater(SpatialFrame frame){
            if(frame==null){observedWater=null;wetAt=double.NegativeInfinity;return;}
            var water=WaterSurface.Measure(Peer,peerMesh,frame);
            if(water==null||observedWater!=null&&water.At<observedWater.At)return;
            observedWater=water;
            if(drinking!=null&&drinking.Session==water.Session&&drinking.Bowl.Matches(water.Bowl)&&water.At>=drinking.At)
                drinking=water;
        }
        internal bool AtOtherWater {get{return drinking!=null&&Abroad&&!Travelling&&supportSession==drinking.Session;}}
        bool MeasuredWater {get{return AtOtherWater&&drinking==observedWater&&drinking.Current(Peer,DateTime.UtcNow);}}
        internal Point? WaterGrip(Bird b,DateTime now){
            if(Travelling||Blocked||observedWater==null||!observedWater.Current(Peer,now)||
               b.WaterBook.Available(Peer.Water)<=0||!(pixelsPerUnit>0))return null;
            var feet=homeFeet+displayed;
            if(Abroad&&supportSession==Peer.Session&&observedWater.Reachable(feet,pixelsPerUnit))return feet;
            var grip=NearestGrip(Peer.Session,now,Peer.Water.Centre);
            if(grip.HasValue&&Abroad&&supportSession==Peer.Session&&(grip.Value-feet).Length<=GripWidth)return null;
            return grip.HasValue&&observedWater.Reachable(grip.Value,pixelsPerUnit)?grip:null;
        }
        // The existing drink drive has already won. Present both reachable
        // sources to the same motor pool, with equal inputs at equal distances.
        internal Point? WaterChoice(Bird b,DateTime now){
            var other=WaterGrip(b,now);
            if(!other.HasValue)return null;
            if(b.WaterBowl>.01&&LandingAvailable(Place.Suluk)){
                var pool=MotorPool.Alternatives(b,2);
                var grips=new[]{HomeAnchor(Place.Suluk),other.Value};
                for(int i=0;i<grips.Length;i++){
                    double span=(grips[i]-(homeFeet+displayed)).Length/Math.Max(1,branchScale);
                    pool.Project(i,b.Thirst);
                    pool.Project(i,1/(1+span));
                    pool.Project(i,span/(1+span),-(b.Fatigue+b.Stress));
                }
                if(pool.Recruit(b)!=1)return null;
            }
            drinking=observedWater;billHeading=double.NaN;
            return other;
        }
        internal Point3D? WaterAim(BirdMotion motion){
            if(!MeasuredWater)return null;
            var feet=homeFeet+displayed;
            if(!drinking.Reachable(feet,pixelsPerUnit))return null;
            return PerchSurface.Surface(motion.X,0)+drinking.Reach(feet,pixelsPerUnit);
        }
        internal WaterRim BowlOpening(BirdMotion m){
            if(!WaterAim(m).HasValue)return null;
            var feet=homeFeet+displayed;var w=drinking.Bowl;
            double unit=pixelsPerUnit;
            return new WaterRim{Bounds=w.Bounds,
                Centre=PerchSurface.Surface(m.X,0)+new Vector3D(drinking.X-feet.X,feet.Y-w.Centre.Y,drinking.Z)/unit,
                Inner=Math.Min(drinking.Radius,w.Radius*.96)/unit,Outer=w.Radius/unit,Depth=w.Bounds.Height/unit};
        }
        internal void WaterContact(Bird b,BirdMotion m){
            billHeading=m.Yaw+m.HeadTurn;
            if(b.Action!=Act.Iciyor||Blocked||Rim==null||Rim.Hit||m.Dip<.9||!MeasuredWater)return;
            var feet=homeFeet+displayed;
            var hook=FeedingPose.Tip(m)-PerchSurface.Surface(m.X,0);
            double dx=feet.X+hook.X*pixelsPerUnit-drinking.X,dz=hook.Z*pixelsPerUnit-drinking.Z;
            double gap=feet.Y-hook.Y*pixelsPerUnit-drinking.Y;
            if(dx*dx+dz*dz<.85*drinking.Radius*drinking.Radius&&gap>=-.007*pixelsPerUnit&&gap<=.045*pixelsPerUnit)
                wetAt=b.ObservationTime;
        }
        internal double Sip(Bird b,double amount){
            if(!(amount>0)||Blocked||!(wetAt>=b.Time-1&&wetAt<=b.Time)||!MeasuredWater)return 0;
            wetAt=double.NegativeInfinity;
            return b.WaterBook.Take(Peer.Water,amount);
        }
    }
}
