using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent spatial check. The swept area is the convex hull of
        // six points. Its edge directions are those of the triangle and v.
        static bool HullOverlap(Point a,Point b,Point c,Rect r,Vector v){
            if(Vector.CrossProduct(b-a,c-a)==0)return false;
            var hull=new[]{a,b,c,a+v,b+v,c+v};
            var corners=new[]{r.TopLeft,r.TopRight,r.BottomLeft,r.BottomRight};
            foreach(var axis in new[]{b-a,c-b,a-c,v,new Vector(1,0),new Vector(0,1)}){
                if(axis.LengthSquared==0)continue;
                Func<Point,double> project=p=>Vector.CrossProduct(axis,(Vector)p);
                if(hull.Min(project)>=corners.Max(project)||corners.Min(project)>=hull.Max(project))return false;
            }
            return true;
        }
        static void LegSweepChecks(){
            var a=new Point();var b=new Point(4,0);var c=new Point(0,4);
            var v=new Vector(10,0);var box=new Rect(6,1,1,1);
            double enter,exit;
            if(!LegProjection.Sweep(a,b,c,box,v,out enter,out exit)||Math.Abs(enter-.3)>1e-12||Math.Abs(exit-.7)>1e-12||
                LegProjection.Sweep(a,b,c,new Rect(6,0,1,2),new Vector(10,10),out enter,out exit)||
                LegProjection.Sweep(a,b,c,new Rect(14,0,1,1),v,out enter,out exit)||
                LegProjection.Sweep(a,b,c,new Rect(6,1,0,1),v,out enter,out exit)||
                LegProjection.Sweep(a,b,c,box,new Vector(double.NaN,0),out enter,out exit)||
                !LegProjection.Sweep(a,b,c,new Rect(6.125,4-1e-8,1e-8,1),v,out enter,out exit)||
                Math.Abs(enter-.612499999)>1e-12||Math.Abs(exit-.612500001)>1e-12)
                throw new Exception("Path bounds, tangency or narrow interval");
            var random=new Random(416);
            Func<Point> point=()=>new Point(random.Next(-9,10),random.Next(-9,10));
            int overlaps=0;
            for(int i=0;i<4096;i++){
                a=point();b=point();c=point();v=i%16==0?new Vector():point()-point();
                box=new Rect(point(),new Size(random.Next(1,6),random.Next(1,6)));
                bool hit=LegProjection.Sweep(a,b,c,box,v,out enter,out exit);
                double back,leave;
                if(hit!=HullOverlap(a,b,c,box,v)||
                    hit!=LegProjection.Sweep(c+v,b+v,a+v,box,-v,out back,out leave))
                    throw new Exception("Swept hull or reversal");
                if(!hit)continue;
                var middle=.5*(enter+exit)*v;
                if(!(0<=enter&&enter<exit&&exit<=1)||Math.Abs(enter+leave-1)>1e-12||
                    Math.Abs(exit+back-1)>1e-12||!LegProjection.Covers(a+middle,b+middle,c+middle,box))
                    throw new Exception("Displacement interval");
                overlaps++;
            }
            Check(overlaps>0&&overlaps<4096,"4.096 üçgen kayması · alan, ters yön ve örtüşme aralığı");
        }
        static void LegProjectionChecks(){
            LegSweepChecks();
            var a=new Point(0,0);var b=new Point(4,0);var c=new Point(0,4);
            var corner=new Rect(2,2,1,1);
            if(LegProjection.Covers(a,b,c,corner)||LegProjection.Covers(a,c,b,new Rect(3,3,1,1))||
                LegProjection.Covers(a,b,c,new Rect(0,-2,4,2))||LegProjection.Covers(a,b,c,Rect.Empty)||
                LegProjection.Covers(a,b,new Point(2,0),new Rect(-1,-1,6,6))||
                !LegProjection.Covers(a,b,c,new Rect(1.9999,2,1,1))||
                !LegProjection.Covers(c,b,a,new Rect(1,1,.1,.1))||
                !LegProjection.Covers(b,a,c,new Rect(-1,-1,6,6))||
                !LegProjection.Covers(a,b,c,new Rect(-1,1,6,.1)))
                throw new Exception("Triangle interior or boundary");
            var bird=Fresh();bird.Action=Act.Dinleniyor;bird.Station=bird.Target=Place.Tunek;At(bird,100);
            var m=new BirdMotion();m.Sample(bird,bird.ObservationTime,false);
            var rig=new Plumage();var first=m.Feet[0].Palm;var origin=PerchSurface.Surface(m.X,0);
            var frame=new Viewport3D();var visual=new ModelVisual3D{Content=rig.Root};
            frame.Children.Add(visual);frame.Measure(new Size(632,400));frame.Arrange(new Rect(0,0,632,400));
            frame.UpdateLayout();
            int views=0;
            foreach(double az in new[]{0.0,-.32,.48})foreach(double scale in new[]{1.0,1.25,2.0}){
                var eye=new Vector3D(Math.Sin(az)*Math.Cos(.36),Math.Sin(.36),Math.Cos(az)*Math.Cos(.36));
                frame.Camera=new OrthographicCamera(new Point3D(0,1.27,0)+10*eye,-eye,new Vector3D(0,1,0),6.32);
                rig.Pose(bird,m,eye);
                var wpf=visual.TransformToAncestor(frame);
                var rx=new Vector3D(Math.Cos(az),0,-Math.Sin(az));
                var right=rx*(.01/scale);var up=Vector3D.CrossProduct(eye,rx)*(.01/scale);
                var home=new Point(-1214,300);
                var moved=new Vector(38*scale,-4*scale);
                var delta=moved.X*right-moved.Y*up;
                var expected=rig.ContactParts(wpf)[BodyProjection.Feet];
                var anchor=wpf.Transform(origin);
                var projection=new LegProjection(new Rect[0],home,origin,right,up);
                projection.Read(rig,m,moved,null);
                if((projection.Bounds.TopLeft-(home+(expected.TopLeft-anchor)*scale+moved)).Length>1e-8||
                    (projection.Bounds.BottomRight-(home+(expected.BottomRight-anchor)*scale+moved)).Length>1e-8)
                    throw new Exception("Projection disagrees with WPF");
                if(az==0){
                    // This strip is below the final rigid mesh. It cuts
                    // both the alternative and the path between endpoints.
                    Func<Rect,LegProjection.Comparison> read=box=>LegProjection.Compare(rig,m,
                        new[]{new Rect(home+(Vector)box.TopLeft*scale,home+(Vector)box.BottomRight*scale)},
                        home,right,up,new Vector(),moved,delta).Value;
                    var strip=read(new Rect(20,13.6,36,.5));
                    var between=read(new Rect(37,3,2,1));
                    var full=read(new Rect(19,-22,38,38));
                    var slot=read(new Rect(19,3,1,1));
                    var firstSlot=new Rect(home+new Vector(19,3)*scale,new Size(scale,scale));
                    var otherSlot=new Rect(home+new Vector(-10,3)*scale,new Size(scale,scale));
                    var both=LegProjection.Compare(rig,m,new[]{otherSlot,firstSlot},home,right,up,
                        new Vector(),moved,delta).Value;
                    if(slot.Held.Legs!=0||slot.Shown.Legs!=0||slot.Between!=3||!(slot.ClearTail>0&&slot.ClearTail<1)||
                        both.Held.Legs!=1||both.Between!=3||both.ClearTail!=slot.ClearTail||
                        full.ClearTail.HasValue||strip.Between!=2||!(strip.ClearTail>.53&&strip.ClearTail<.54))
                        throw new Exception("Independent obstacles or endpoint-only comparison");
                    // Reproject at two static offsets bracketing the reported
                    // last exit. Keep the fixture order independent of the path.
                    var probe=new LegProjection(new[]{firstSlot},home,origin,right,up);
                    double stop=1-slot.ClearTail.Value;
                    if(probe.Read(rig,m,(stop-.0001)*moved,null).Legs==0||
                        probe.Read(rig,m,(stop+.0001)*moved,null).Legs!=0)
                        throw new Exception("Last exit disagrees with fixed placement");
                    if(strip.Shown.Box||strip.OnWood.Legs==0||strip.OnWood.Legs==3||
                        !between.Shown.Box||between.Shown.Legs!=0||!between.OnWood.Box||between.OnWood.Legs!=0||
                        full.Held.Legs!=0||full.Shown.Legs!=3||full.OnWood.Legs!=3)
                        throw new Exception("Projected strip, open gap or full cover");
                }
                if(LegProjection.Compare(rig,m,new Rect[0],home,right,right,new Vector(),moved,delta).HasValue||
                    LegProjection.Compare(rig,m,new Rect[0],home,right,up,new Vector(),moved,new Vector3D(10,0,0)).HasValue||
                    m.Feet[0].Palm!=first||rig.ContactParts(wpf)[BodyProjection.Feet]!=expected)
                    throw new Exception("Invalid alternative or modified rig");
                views++;
            }
            Check(views==9,"Bacak izdüşümü üç açı ve üç ölçekte WPF ile aynı, ayaklar arasındaki boşluk korunuyor");
        }
    }
}
