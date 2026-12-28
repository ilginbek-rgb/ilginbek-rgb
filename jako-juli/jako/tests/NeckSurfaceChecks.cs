using System;
using System.Linq;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static PeerSilhouette ProjectedWall(Rect r){
            var vertices=new[]{r.TopLeft,r.TopRight,r.BottomLeft,r.BottomRight}
                .Select(p=>new Point3D(p.X,p.Y,0)).ToArray();
            return PeerSilhouette.Project(new WireScene{Vertices=vertices,Indices=new[]{0,1,2,2,1,3},Group=new byte[]{1,1,1,1}});
        }
        static void NeckSurfaceChecks(string dir){
            int cases=0;
            foreach(int sign in new[]{1,-1})foreach(double height in new[]{36.0,40.0,44.0,55.0})
            for(int d=1;d<=19;d++){
                double depth=.25*d;
                var box=new Rect(sign>0?28-depth:-36+depth,-height/2,16,height);
                var peer=ContactSurface(dir,box);peer.Outline=ProjectedWall(box);
                var shape=TestProfile(peer);var neck=new NeckContact();
                for(int j=-48;j<=48;j++){
                    var grip=new Vector(0,j*.25);neck.Clear();
                    var shift=neck.Fit(shape,grip,10);
                    if((shift-new Vector(-sign*depth,0)).Length>1e-7||peer.OccupiedBody.Any(r=>shape.Intersects(r,grip)))
                        throw new Exception("Düz yüzeyin iç sınırı başa ek yük verdi");
                    Array.Reverse(peer.Outline.Strips);
                    var reversed=neck.Fit(shape,grip,10);
                    if((shift-reversed).Length>1e-7)throw new Exception("Yüzey sırası boynu kaydırdı");
                    cases++;
                }
            }
            Check(cases==14744,"14.744 temasta gaga ve baş düz yüzeyin şeritleri boyunca ek yük veya çakışma olmadan kayıyor");
            ObliqueNeckContact(dir);
            LoadedNeckLimit(dir);
            RenderedNeckSeams(dir);
            StrideContactChecks(dir);
            RailSurfaceChecks(dir);
        }
        static void StrideContactChecks(string dir){
            var trunk=new[]{(int)ContactSite.Body,(int)ContactSite.LeftWing,(int)ContactSite.RightWing,
                ContactSweep.BodyBands,ContactSweep.BodyBands+1,ContactSweep.BodyBands+2};
            var cranial=new[]{(int)ContactSite.Head,(int)ContactSite.Beak,ContactSweep.Jaw};
            int clear=0,solid=0,guard=0;
            foreach(int sign in new[]{-1,1})foreach(double scale in new[]{.75,1.0,1.5}){
                var end=new Point(500,500);
                var wall=new Rect(sign<0?482:500,450,18,18);
                var peer=ContactSurface(dir,wall);
                foreach(int probe in cranial)for(int mode=0;mode<9;mode++){
                    var b=Fresh();var room=b.Room;b.Action=Act.Yuruyor;b.Time=1000;b.Duration=4;
                    b.Station=Place.Tunek;b.Target=sign>0?Place.Suluk:Place.Yemlik;
                    int seed=b.Seed;var purpose=b.Mind.Intention;
                    room.SetRail(new[]{new Point(200,500),new Point(800,500)},new Rect[0]);
                    room.SetAnchor(Place.Tunek,end);
                    room.SetAnchor(Place.Suluk,new Point(700,500));
                    peer.Fixtures=mode==7?new[]{wall}:new Rect[0];
                    room.UpdatePeer(peer);
                    Func<bool,Vector> frame=second=>{
                        var patches=Enumerable.Repeat(Rect.Empty,ContactSweep.Count).ToArray();
                        Func<double,double,double,double,Rect> piece=(x,y,w,h)=>new Rect(
                            (sign<0?-x-w:x)/scale,(y-50)/scale,w/scale,h/scale);
                        foreach(var p in trunk)patches[p]=piece(-35,3,15,20);
                        // The bill clears the top and the skull clears the
                        // side, but the single head box covers the corner.
                        double lead=second?0:-14;
                        patches[cranial[0]]=piece(lead-19,-8,15,16);
                        patches[cranial[1]]=piece(lead-6,-6,10,4);
                        patches[cranial[2]]=piece(lead-7,-3,9,2);
                        if(mode==1&&second)patches[probe]=piece(-2,3,4,4);
                        if(mode==2)patches[probe]=piece(second?22:-6,3,4,4);
                        var head=Rect.Empty;
                        foreach(var p in cranial)head.Union(patches[p]);
                        Func<Rect,Rect> map=p=>new Rect(end+scale*(Vector)p.TopLeft,end+scale*(Vector)p.BottomRight);
                        var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                        parts[0]=map(patches[trunk[0]]);parts[BodyProjection.Head]=map(head);
                        parts[BodyProjection.Feet]=map(piece(-28,44,12,10));
                        var whole=Rect.Union(Rect.Union(parts[0],parts[BodyProjection.Head]),parts[BodyProjection.Feet]);
                        room.Layout(whole,end,parts);
                        if(mode==3&&second||mode==4&&!second)patches[probe]=Rect.Empty;
                        if(mode==5&&second)patches[cranial[0]].Offset(-sign*4,0);
                        room.LayoutTrunk(patches,new Point(),scale);
                        return room.Position(b,whole);
                    };
                    frame(false);b.Fraction=mode==6?.3:.04;
                    if(mode==8)b.Action=Act.Ucuyor;
                    var offset=frame(true);
                    if((mode==0?room.Blocked||offset.Length>1e-8:!room.Blocked||offset.Length<1e-8)||
                       b.Seed!=seed||b.Mind.Intention!=purpose)
                        throw new Exception("Adımda baş ve gaga teması "+mode+" / "+probe+" / "+scale+" / "+sign);
                    if(mode==0)clear++;
                    else if(mode<=2)solid++;
                    else guard++;
                }
            }
            Check(clear==18,"Adımda baş ile gaga arasındaki boş köşe iki yönde üç ölçekte serbest");
            Check(solid==36,"Baş, gaga ve çenenin teması ile kareler arasındaki geçiş ayrı ayrı katı");
            Check(guard==108,"Eksik, uyumsuz ve kesintili ölçümde, sabit cisimde ve uçuşta tam baş sınırı korunuyor");
        }
        static void ObliqueNeckContact(string dir){
            int cases=0,deep=0;
            foreach(int sign in new[]{-1,1})foreach(bool reverse in new[]{true,false})
            foreach(double x in new[]{.5,1.0,1.75,2.0,2.25,2.75,3.0,3.75,4.0,4.5})
            foreach(double y in new[]{.25,.5,1,1.5,2,2.5,3}){
                var wall=new Rect(28-x,-10,12,20);double h=10-.5*(x+y);
                var corner=new Rect(h,sign>0?h:-h-12,12,12);
                var peer=ContactSurface(dir,Rect.Union(wall,corner),"corner",reverse?new[]{wall,corner}:new[]{corner,wall});
                var shape=TestProfile(peer);var shift=new NeckContact().Fit(shape,new Vector(),100);
                // The rectangular bill requires a >= x. The diamond crown
                // requires a+b >= x+y. Minimise a^2+b^2 analytically.
                double a=Math.Max(x,.5*(x+y));var expected=new Vector(-a,-sign*(x+y-a));
                if(expected.Length>4.8){expected*=4.8/expected.Length;deep++;}
                else if(peer.OccupiedBody.Any(r=>shape.Intersects(r,new Vector())))
                    throw new Exception("Gaga ve baş birlikte ayrılabildiği halde gövdeye yük kaldı");
                if((shift-expected).Length>1e-7)throw new Exception("İki yüzeyde gereksiz boyun gerilimi oluştu");
                cases++;
            }
            Check(cases==280&&deep==20,"280 eğik çift temasta ortak çözüm geometrik en kısa kaymayla eşleşiyor, 20 derin temasta boyun sınırı korunuyor");
        }
        static void LoadedNeckLimit(string dir){
            int cases=0;
            foreach(int sign in new[]{-1,1})foreach(double depth in new[]{.25,1.2,2.25,3,3.75,4.5,4.79,4.8}){
                var initial=ContactSurface(dir,new Rect(-15,sign>0?-27.5:15.5,30,12));
                var wall=ContactSurface(dir,new Rect(28-depth,-12,10,24));
                foreach(double elapsed in new[]{.001953125,.0078125,.015625,.03125,.0625}){
                    var neck=new NeckContact();neck.Fit(TestProfile(initial),new Vector(),100);
                    var shape=TestProfile(wall);var shift=neck.Fit(shape,new Vector(),100+elapsed);
                    double spare=Math.Sqrt(Math.Max(0,4.8*4.8-depth*depth));
                    var expected=new Vector(-depth,sign*Math.Min(4.5*Math.Exp(-20*elapsed),spare));
                    if((shift-expected).Length>1e-6||wall.OccupiedBody.Any(r=>shape.Intersects(r,new Vector())))
                        throw new Exception("Önceki yük yeni yüzeyde gaganın içeri girmesine neden oldu");
                    cases++;
                }
            }
            Check(cases==80,"80 yük değişiminde gaga yeni yüzeye teğet kalırken önceki esneme kalan hareket alanında gevşiyor");
        }
        static void RenderedNeckSeams(string dir){
            int frames=0;
            var scene=new AviaryScene{Width=490,Height=268};ArrangeView(scene,490,268);
            var b=Fresh();var room=b.Room;b.Time=1000;b.Action=Act.Bakiniyor;b.Station=b.Target=Place.Tunek;
            scene.Pose(b);var centre=scene.GroundBelowFeet();var head=scene.ContactParts()[BodyProjection.Head];
            foreach(double scale in new[]{1.0,1.5,2.0}){
                var origin=new Point(-1510,831);
                Func<Point,Point> pixel=p=>origin+scale*(Vector)p;
                var feet=pixel(centre);room.SetRail(scene.BranchProfile().Select(pixel).ToArray(),null);
                var top=pixel(head.TopRight);
                foreach(double depth in new[]{1.0,1.8,2.25,2.8}){
                    var box=new Rect(top.X-depth*scale,top.Y-12*scale,52*scale,(head.Height+24)*scale);
                    var peer=room.Peer=ContactSurface(dir,box);
                    for(int i=0;i<32;i++){
                        scene.Pose(b);box.Y=top.Y-12*scale+i*.20*scale;
                        peer.Outline=ProjectedWall(box);
                        if(i%2!=0)Array.Reverse(peer.Outline.Strips);
                        var fit=scene.FitHead(b,origin,scale,feet);
                        if(fit==null||(fit.Yield+new Vector(depth*scale,0)).Length>1e-6||
                            peer.OccupiedBody.Any(r=>fit.Intersects(r,new Vector())))throw new Exception("İzdüşümde gaga şerit sınırında kaydı");
                        var parts=scene.ContactParts().Select(p=>p.IsEmpty?Rect.Empty:new Rect(pixel(p.TopLeft),pixel(p.BottomRight))).ToArray();
                        var bounds=scene.BirdBounds();var home=new Rect(pixel(bounds.TopLeft),pixel(bounds.BottomRight));
                        room.Layout(home,feet,parts);
                        if(room.Position(b,home,fit).Length>1e-7||room.Blocked)throw new Exception("Temas ayakları daldan kaydırdı");
                        frames++;
                    }
                }
            }
            Check(frames==384,"384 üç boyutlu izdüşümde yalnız şerit sınırları kaydığında gaga yüksekliği ve dal tutuşu sabit kalıyor");
        }
    }
}
