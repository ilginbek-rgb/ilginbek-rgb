using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void LegProjectionChecks(){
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
                    // This strip is below the rigid mesh and cuts only the
                    // alternative. A second offset would miss it entirely.
                    Func<Rect,LegProjection.Comparison> read=box=>LegProjection.Compare(rig,m,
                        new[]{new Rect(home+(Vector)box.TopLeft*scale,home+(Vector)box.BottomRight*scale)},
                        home,right,up,new Vector(),moved,delta).Value;
                    var strip=read(new Rect(20,13.6,36,.5));
                    var between=read(new Rect(37,3,2,1));
                    var full=read(new Rect(19,-22,38,38));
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
