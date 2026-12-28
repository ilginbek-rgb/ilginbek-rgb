using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Media.Imaging;
using D=System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        static void RearHollowChecks(string dir){
            FrontWallChecks(dir);
            var workArea=new D.Rectangle(0,0,1920,1032);
            var site=QuietCorner.RearSite(workArea,1,new Point(1589,957),new Point(1012,942));
            var model=new NestHollow();ArrangeView(model.View,site.Width,site.Height);
            var at=DateTime.UtcNow;
            Vector origin=new Vector(site.X,site.Y);
            var branch=new NeighbourHabitat{Session="new",Scale=1,Left=model.Grip(false)+origin,Right=model.Grip(true)+origin,Radius=model.GripRadius(),
                Body=new Rect(site.X,site.Y,site.Width,site.Height),Hollow=true,DepthPx=-320,Projection=new Rect(site.X,site.Y,site.Width,site.Height)};
            var mesh=new NestClient().Read(branch,at);
            var centre=branch.Left+.5*(branch.Right-branch.Left);
            Check(site.Bottom==workArea.Bottom-7&&site.Contains(1300,942)&&site.Contains(1300,957)&&
                site==QuietCorner.RearSite(workArea,1,new Point(1589,890),new Point(1012,808))&&mesh!=null&&mesh.Parts.Count>0,
                "Ortak yuva alt kenarda iki tüneğin arkasında, dal ile duvar aynı izdüşümde");
            var client=new NestClient();
            var onFile=Path.Combine(dir,"hollow-3d.json");
            var json=new System.Web.Script.Serialization.JavaScriptSerializer();
            var packet=new{version=1,id="shared-hollow-v1",session="new",utcMs=NeighbourHabitat.Milliseconds(at),
                entranceShape=new{cx=site.X+232,cy=site.Y+151},depthPx=branch.DepthPx,
                projection=new{x=site.X,y=site.Y,width=site.Width,height=site.Height},
                perch=new{x0=branch.Left.X,y0=branch.Left.Y,x1=branch.Right.X,y1=branch.Right.Y,radius=branch.Radius},
                body=new{x=site.X,y=site.Y,width=site.Width,height=site.Height}};
            File.WriteAllText(onFile,json.Serialize(packet));
            branch=NeighbourHabitat.Read(onFile,"",at);
            var verified=client.Read(branch,at);
            Check(branch!=null&&branch.BehindRails&&verified!=null&&verified==client.Read(branch,at.AddSeconds(1))&&
                client.Read(NeighbourHabitat.Read(onFile,"",at.AddSeconds(4)),at.AddSeconds(4))==null,
                "Aynı yuva ağı yeniden kullanılıyor, süresi geçen yayın gözde kalmıyor");
            branch.Left+=new Vector(8,0);
            Check(client.Read(branch,at)==null,"Görüntü ve temas hattı uyuşmuyorsa gözde dal uydurulmuyor");
            branch.Left-=new Vector(8,0);
            var life=new NestLifetime();
            Check(life.Active(1,true,true)&&life.Active(400,false,true)&&life.Active(630,true,false)&&
                life.Active(719,false,false)&&!life.Active(720,false,false),
                "Yayıncı tek kuşla yaşıyor, son kuş da gidince yeniden açılış için süre tanıyor");
            var small=new D.Rectangle(-700,10,700,460);
            Check(small.Contains(QuietCorner.RearSite(small,1.75,new Point(-685,400),null)),
                "Tek tünek, yüksek ölçek ve negatif koordinatta arka yuva ekranda kalıyor");
            foreach(double x in new[]{1012.0,1589}){
                var d=new Vector3D(centre.X-x,840-centre.Y,branch.DepthPx);d.Normalize();
                var ax=Vector3D.CrossProduct(new Vector3D(0,1,0),d);ax.Normalize();
                var o=new Point3D();
                var eye=new EyePose(o-.05*ax,o+.05*ax,Vector3D.CrossProduct(d,ax),0,0){Desktop=new Point(x,840),PixelsPerUnit=100};
                var view=new SpatialRetina(eye,at).Observe(new RetinalField(32,18,RetinalAim.Centre,at),null,null,null,mesh,null,branch);
                var spans=view.Supports.Select(edge=>(branch.Right-branch.Left).Length*(edge.End-edge.Start)).ToArray();
                Check(view.Pixels[15]>0&&spans.DefaultIfEmpty(0).Max()>150,
                    "Eşik arkasında kalan dal tüneğin göz hizasından kesintisiz görünüyor · "+x);
                var marker=eye.ToDesktop(o);
                eye.AtDepth(-320);eye.AtDepth(-320);
                var moved=eye.ToDesktop(o+eye.Shift);
                Check(Near(moved.Z,marker.Z-320)&&Near(moved.X,marker.X)&&Near(moved.Y,marker.Y)&&
                    (eye.FromDesktop(marker)-(o-eye.Origin)).Length<1e-8,
                    "Göz ve gövde arkaya bir kez taşınıyor, ön tünek aynı yerde kalıyor · "+x);
                var b=Fresh();var room=b.Room;b.Station=b.Target=Place.Tunek;
                b.Mind.Intention=Intent.Look;
                var scene=new AviaryScene{Width=630,Height=344};ArrangeView(scene,630,344);scene.Pose(b);
                var shift=new Point(x,955)-scene.GroundBelowFeet();
                foreach(Place p in Enum.GetValues(typeof(Place)))room.SetAnchor(p,scene.Support(p)+shift);
                Func<Point> tick=()=>{
                    scene.Pose(b);
                    var parts=scene.ContactParts().Select(r=>Shift(r,shift)).ToArray();
                    var bounds=Shift(scene.BirdBounds(),shift);var feet=scene.GroundBelowFeet()+shift;
                    scene.MeasureFlightLayout(room,bounds,feet,parts,1);
                    return feet+room.Position(b,bounds);
                };
                room.Nest=branch;room.EyeSupports=view.Supports;
                tick();
                if(!room.ChooseOutside(b,0))throw new Exception("No available perch");
                b.Duration=room.Begin(b,Place.Tunek,Act.Bakiniyor);b.Action=Act.Ucuyor;
                int blocked=0;double previous=0;
                Point last=new Point();
                for(int k=0;k<=b.Duration*60;k++){
                    double t=k/60.0;b.Elapsed=(int)t;b.Time=1000+b.Elapsed;b.Fraction=t-b.Elapsed;
                    last=tick();if(room.Blocked)blocked++;
                    double z=room.Depth(b);
                    if(!(z<=previous+1e-6&&z>=branch.DepthPx-.01))throw new Exception("Depth jumps");
                    previous=z;
                }
                room.Arrive(b);
                if(!room.InHollow||blocked!=0||!Near(room.Depth(b),branch.DepthPx))throw new Exception("missed landing");
                b.Action=Act.Dinleniyor;
                var m=new BirdMotion();m.Sample(b,b.Time,true);room.PlaceFeet(m,.94);
                Check(m.Feet.All(f=>f.RemoteWeight>=.99&&f.Load>0&&f.RemoteRadius>0&&f.X>=f.RemoteLeft&&f.X<=f.RemoteRight),
                    "Yalnız gözdeki daldan hesaplanan rotada iki ayak da arka dalda yük taşıyor · "+x);
            }
        }

        static void HollowCapacityChecks(string dir){
            RearHollowChecks(dir);
            var work=new D.Rectangle(0,0,1920,1032);
            var site=QuietCorner.Site(work,1,false,true);
            var shape=new Rect(site.X,site.Y,site.Width,site.Height);
            var home=new Rect(1230,719,718,475);
            var visitor=new NeighbourHabitat{Body=new Rect(6,815,183,183),Left=new Point(807,942),Right=new Point(1217,942)};
            Check(site.Left==7&&site.Bottom==1025&&QuietCorner.OverlapsHabitat(shape,home,visitor)&&
                !QuietCorner.FixedObstacle(shape,home,visitor),"Kovuğun dalında bir kuş dururken yeniden açılış köşeyi değiştirmez");
            visitor.Fixtures=new[]{new Rect(60,908,63,30)};
            Check(QuietCorner.FixedObstacle(shape,home,visitor)&&QuietCorner.FixedObstacle(shape,shape,null),
                "Kalıcı kaplar ve diğer dal yuvanın genişletilen alanıyla çakışamaz");
            var small=new D.Rectangle(-480,-240,315,201);
            Check(small.Contains(QuietCorner.Site(small,1.75,false,true)),"Dar ve negatif koordinatlı çalışma alanında da kütük ekran içinde kalır");
            var h=new NestHollow();int w=site.Width,height=site.Height;
            ArrangeView(h.View,w,height);
            var state=new NeighbourHabitat{Left=h.Grip(false),Right=h.Grip(true),Scale=1,Radius=h.GripRadius(),
                Hollow=true,Opacity=.22,Body=h.Outline(),Session="test-hollow"};
            var opening=h.Opening();
            var rim0=h.EntranceRim(false);var rim1=h.EntranceRim(true);
            var floor0=h.FloorEnd(false);var floor1=h.FloorEnd(true);
            Check(rim0.X>=floor0.X&&rim1.X<=floor1.X&&rim1.X-rim0.X>220&&opening.Contains(rim0)&&opening.Contains(rim1)&&
                Math.Max(rim0.Y,rim1.Y)+5<Math.Min(floor0.Y,floor1.Y)&&Math.Min(rim0.Y,rim1.Y)-opening.Top>190&&
                Math.Min(rim0.Y,rim1.Y)-Math.Max(state.Left.Y,state.Right.Y)>22,
                "Giriş eşiği açıklığı kapatmadan iki uygulamanın ortak iç tabanının üzerinde kalır");
            Check(opening.Width>350&&opening.Height>205&&h.FloorEnd(true).X-h.FloorEnd(false).X>345&&
                h.Floor().Y-h.Ceiling().Y>215&&h.Floor().Y-state.Right.Y>=46,
                "İç taban, giriş ve dal altındaki kuyruk boşluğu iki kapalı kanatlı model için geniştir");
            var wall=new StreamGeometry();
            using(var c=wall.Open()){
                var loop=h.HoleContour();c.BeginFigure(loop[0],true,true);c.PolyLineTo(loop.Skip(1).ToArray(),true,false);
            }
            // Folded body, head and tail extents relative to the feet from
            // each renderer's physical-pixel contact reports. No living state.
            var broad=new[]{new Rect(-39,-95,120,109),new Rect(-61,-124,58,41),new Rect(17,-7,59,53)};
            var slim=new[]{new Rect(-53,-104,135,108),new Rect(-41,-108,71,58),new Rect(20,-18,58,46)};
            Func<Rect[],bool,Rect[]> fit=(parts,right)=>parts.Select(rect=>{
                if(right)rect.X=-rect.Right;
                return rect;
            }).ToArray();
            Func<Rect[],Point,Rect[]> shift=(parts,at)=>parts.Select(rect=>{rect.Offset((Vector)at);return rect;}).ToArray();
            foreach(bool swap in new[]{false,true}){
                var a=fit(swap?slim:broad,false);var b=fit(swap?broad:slim,true);
                var left=state.Landing(a,new Point(148,215),new Rect[0],0,1,43);
                var first=shift(a,left.Value);
                var right=state.Landing(b,new Point(321,215),first,0,1,43);
                var second=shift(b,right.Value);
                Check(first.All(r=>!second.Any(s=>s.IntersectsWith(r)))&&first.Concat(second).All(r=>
                    new[]{r.TopLeft,r.TopRight,r.BottomLeft,r.BottomRight}.All(p=>wall.FillContains(p))),
                    "Aynı iç dalda iki ayrı ayak izi ve çakışmayan gövde, baş, kuyruk izdüşümleri · "+(swap?"ikinci sıra":"ilk sıra"));
            }
            var rendered=new RenderTargetBitmap(w,height,96,96,PixelFormats.Pbgra32);
            rendered.Render(h.View);
            var pixels=new byte[4*w*height];rendered.CopyPixels(pixels,4*w,0);
            var now=DateTime.UtcNow;
            foreach(int background in new[]{20,238}){
                using(var copy=new D.Bitmap(w,height)){
                    for(int y=0;y<height;y++)for(int x=0;x<w;x++){
                        int k=4*(y*w+x);
                        double under=background*(1-.22*pixels[k+3]/255.0);
                        copy.SetPixel(x,y,D.Color.FromArgb((int)(under+.22*pixels[k+2]),(int)(under+.22*pixels[k+1]),(int)(under+.22*pixels[k])));
                    }
                    var edges=PerchSight.VisibleRuns(copy,new D.Rectangle(0,0,w,height),state,now);
                    Check(edges.Any(r=>r.Start<.10&&r.End>.90),
                        "İç dal %22 opaklıkta ekrandaki kenar algısından geçer · arka plan "+background);
                }
            }
            var origin=new Point(-1800,42);
            var mesh=h.DesktopSurfaces(origin,1.5,now);
            var bounds=new Rect(origin,new Size(w*1.5,height*1.5));
            var points=mesh.Parts.SelectMany(t=>t.Points).ToArray();
            Check(new[]{rim0,rim1}.All(r=>points.Any(p=>
                Math.Abs(p.X-origin.X-r.X*1.5)<.01&&Math.Abs(p.Y-origin.Y-r.Y*1.5)<.01)),
                "Paylaşılan eşik uçları görünür ahşap ağacın iki gerçek köşesinden ölçülür");
            Check(mesh.Parts.Count(t=>t.Kind==SpatialRetina.NestBough)==1&&mesh.Parts.Any(t=>t.Kind==15)&&
                mesh.Parts.All(t=>(t.Kind==15||t.Kind==SpatialRetina.NestBough)&&t.Colours.Length==t.Points.Length)&&
                points.All(p=>bounds.Contains(p.X,p.Y))&&points.Any(p=>p.Z>10)&&points.Any(p=>p.Z< -40),
                "Görüşe giden kütük, dal ve yongalar aynı pencere içinde doğru derinliğe yansır");
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(rendered));
            using(var output=File.Create(Path.Combine(dir,"ortak-yuva-iki-kus.png")))encoder.Save(output);
        }
    }
}
