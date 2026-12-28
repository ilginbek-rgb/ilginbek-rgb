using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void RailCornerChecks(string dir){
            var trunk=new[]{(int)ContactSite.Body,(int)ContactSite.LeftWing,(int)ContactSite.RightWing,
                ContactSweep.BodyBands,ContactSweep.BodyBands+1,ContactSweep.BodyBands+2};
            var cranial=new[]{(int)ContactSite.Head,(int)ContactSite.Beak,ContactSweep.Jaw};
            int held=0;
            foreach(int sign in new[]{-1,1})foreach(bool reverse in new[]{false,true}){
                var b=Fresh();var room=b.Room;b.Action=Act.Yuruyor;b.Time=1000;b.Duration=4;
                b.Station=Place.Tunek;b.Target=sign>0?Place.Suluk:Place.Yemlik;
                var intent=b.Mind.Intention;int seed=b.Seed;
                var origin=new Point(500,500);
                room.SetRail(new[]{new Point(200,500-sign*30),new Point(800,500+sign*30)},new Rect[0]);
                room.SetAnchor(Place.Tunek,origin);
                room.SetAnchor(Place.Suluk,new Point(700,500+sign*20));
                Func<double,double,double,double,Rect> piece=(x,y,w,h)=>new Rect(sign<0?-x-w:x,y-50,w,h);
                Func<Rect,Point,Rect> map=(p,end)=>new Rect(end+(Vector)p.TopLeft,p.Size);
                // A step down the slope puts the breast over the lower edge.
                // The upper face already limits the beak to three pixels of
                // travel, enough to keep the breast clear along the rail.
                var lower=map(piece(2,0,120,44),origin);var upper=map(piece(28.35,-45,30,50),origin);
                room.UpdatePeer(ContactSurface(dir,Rect.Union(lower,upper),"rail",
                    reverse?new[]{upper,lower}:new[]{lower,upper}));
                Func<Point,Vector> frame=end=>{
                    var patches=Enumerable.Repeat(Rect.Empty,ContactSweep.Count).ToArray();
                    foreach(var p in trunk)patches[p]=piece(-32,-23,38,21);
                    foreach(var p in cranial)patches[p]=piece(15,-35,10,7);
                    var parts=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                    parts[0]=map(patches[trunk[0]],end);
                    parts[BodyProjection.Head]=map(patches[cranial[0]],end);
                    parts[BodyProjection.Feet]=map(piece(-14,49,16,2),end);
                    var whole=Rect.Union(Rect.Union(parts[0],parts[BodyProjection.Head]),parts[BodyProjection.Feet]);
                    room.Layout(whole,end,parts);room.LayoutTrunk(patches,new Point(),1);
                    return room.Position(b,whole);
                };
                b.Elapsed=3;b.Fraction=.92;frame(origin);b.Fraction=.96;
                var offset=frame(origin+new Vector(sign*30,3));
                b.Elapsed=b.Duration;b.Time=1001;b.Fraction=0;
                if(!room.Blocked||Math.Abs(offset.X+sign*27)>1e-8||Math.Abs(offset.Y+2.7)>1e-8||
                    !room.RetainResidentGrip(b)||room.Abroad||room.Travelling||
                    b.Seed!=seed||b.Mind.Intention!=intent)
                    throw new Exception("Yan sınırda eğimli dal tutuşu kayboldu");
                held++;
            }
            Check(held==4,"İki yönde ve iki yüzey sırasında, yandan sınırlanan adım eğimli dalın üzerinde kaldı");
        }
        static void RailSurfaceChecks(string dir){
            RailCornerChecks(dir);
            int valid=0,guarded=0,walking=0,lips=0,pending=0;
            foreach(double scale in new[]{.7,1.0,1.6})foreach(int sign in new[]{-1,1}){
                var origin=new Point(420,370);
                Func<double,double,Point> at=(x,y)=>origin+new Vector(sign*x*scale,y*scale);
                Func<double,double,double,double,Rect> box=(x,y,w,h)=>new Rect(at(x,y),at(x+w,y+h));
                var now=DateTime.UtcNow;
                Func<int,int,NeighbourHabitat> pose=(ms,mode)=>{
                    var parts=new List<object>();
                    Action<string,Rect> add=(name,r)=>parts.Add(new{part=name,x=r.X,y=r.Y,width=r.Width,height=r.Height});
                    add("body",box(mode==3?6:mode==14?2:mode==15?4:0,25,120,110));
                    add("neck",box(84,25,44,40));
                    add("head",box(mode==4?51:ms<0?96:99,0,55,32));
                    add("foot",box(mode==5?5:50,mode==6?55:104,19,45));
                    add("tail",box(mode==7?76:4,122,46,58));
                    add("foot",box(76,104,14,45));
                    if(mode==8){add("wing",box(-15,25,70,50));add("wing",box(95,25,70,50));}
                    if(mode==9)parts.RemoveAt(2);
                    var board=box(-10,0,180,180);
                    var packet=new{version=1,id="remote",session=mode==10?"other":"edge",
                        utcMs=NeighbourHabitat.Milliseconds(now.AddMilliseconds(ms)),
                        pose=mode==2?"airborne":"perched",scaleFactor=scale,depthPx=mode==11?10:0,
                        perch=new{x0=200,y0=520,x1=720,y1=520},
                        body=new{x=board.X,y=board.Y,width=board.Width,height=board.Height},bodyParts=parts};
                    var path=Path.Combine(dir,"rail-surface.json");
                    File.WriteAllText(path,new JavaScriptSerializer().Serialize(packet));
                    return NeighbourHabitat.Read(path,"self",now);
                };
                var mesh=new WireScene{Session="edge",At=now.AddMilliseconds(-250),
                    Vertices=new[]{at(60,0),at(150,0),at(150,180),at(0,180),at(0,80)}
                        .Select(p=>new Point3D(p.X,p.Y,0)).ToArray(),
                    Group=new byte[]{1,1,1,1,1},Indices=new[]{0,1,2,0,2,3,0,3,4}};
                mesh.Outline=PeerSilhouette.Project(mesh);
                var b=Fresh();var room=b.Room;b.Action=Act.Yuruyor;b.Time=1000;b.Duration=4;
                b.Station=Place.Tunek;b.Target=sign>0?Place.Suluk:Place.Yemlik;
                var intent=b.Mind.Intention;int seed=b.Seed;
                var before=pose(-500,0);var peer=pose(0,0);
                room.UpdatePeer(before);room.UpdatePeer(peer);
                var raw=peer.OccupiedBody.ToArray();
                var corner=box(5,35,5,4);
                for(int repeat=0;repeat<3;repeat++){
                    room.MatchSurface(mesh,now);
                    var rail=peer.RailBody.ToArray();
                    if(peer.Outline!=null||!peer.OccupiedBody.SequenceEqual(raw)||!raw[0].Contains(corner)||
                       rail.Any(r=>NeighbourHabitat.Penetrates(r,corner))||!rail.All(peer.IsBodyPart)||
                       !raw.Skip(1).All(rail.Contains)||!peer.CoversGrip(at(55,125)))
                        throw new Exception("Sırt ayrıntısı başa, görüşe veya ayaklara taşındı");
                    foreach(var strip in mesh.Outline.Strips){
                        var shared=Rect.Intersect(strip,raw[0]);
                        if(shared.IsEmpty||shared.Width==0||shared.Height==0)continue;
                        // Check the whole shared area, including every row seam.
                        foreach(var p in new[]{shared.TopLeft,shared.TopRight,shared.BottomLeft,shared.BottomRight})
                            if(!rail.Any(r=>{r.Inflate(.00001,.00001);return r.Contains(p);}))
                                throw new Exception("Çizilen sırtın bir bölümü açıldı");
                    }
                    valid++;
                }
                var foot=at(-35,135);
                room.SetRail(new[]{new Point(20,foot.Y),new Point(830,foot.Y)},new Rect[0]);
                room.SetAnchor(Place.Tunek,foot);room.SetAnchor(Place.Suluk,foot+new Vector(180,0));
                Func<Rect,Vector> move=head=>{
                    var pieces=Enumerable.Repeat(Rect.Empty,BodyProjection.PartCount).ToArray();
                    pieces[0]=box(-66,62,42,38);pieces[BodyProjection.Head]=head;
                    pieces[BodyProjection.Feet]=box(-42,124,14,20);
                    var whole=Rect.Union(Rect.Union(pieces[0],head),pieces[BodyProjection.Feet]);
                    room.Layout(whole,foot,pieces);b.Fraction+=.04;
                    return room.Position(b,whole);
                };
                move(box(-13,35,5,4));
                if(move(corner).Length>1e-8||room.Blocked||move(box(55,35,5,4)).Length<1||
                    !room.Blocked||b.Seed!=seed||b.Mind.Intention!=intent)
                    throw new Exception("Dalda boş omuz köşesi ile ölçülen yüzey ayrılmadı");
                walking++;
                var ahead=new WireScene{Session="edge",At=now.AddMilliseconds(120),Outline=mesh.Outline};
                var confirmed=peer.RailBody.ToArray();
                room.MatchSurface(ahead,now.AddMilliseconds(150));
                if(peer.Outline!=null||peer.RailBody.Any(r=>NeighbourHabitat.Penetrates(r,corner))||
                    !confirmed.All(peer.RailBody.Contains))
                    throw new Exception("Yeni duruşu beklerken doğrulanmış konum silindi");
                ahead.Outline=ProjectedWall(box(0,0,150,180));
                room.MatchSurface(ahead,now.AddMilliseconds(170));
                if(!peer.RailBody.Any(r=>NeighbourHabitat.Penetrates(r,corner))||
                    !confirmed.All(peer.RailBody.Contains))
                    throw new Exception("Yeni yüzeyin kapattığı aralık açık kaldı");
                room.MatchSurface(ahead,now.AddMilliseconds(2800));
                if(!peer.RailBody.SequenceEqual(raw))throw new Exception("Bekleyen kare eskisinin süresini uzattı");
                pending++;
                room.MatchSurface(mesh,now);
                room.MatchSurface(null,now);
                if(!peer.RailBody.SequenceEqual(raw))throw new Exception("Geri çekilen yüzey boşluk bıraktı");
                room.MatchSurface(mesh,now.AddSeconds(4));
                if(!peer.RailBody.SequenceEqual(raw))throw new Exception("Süresi geçen sırt kullanıldı");
                for(int mode=1;mode<=13;mode++){
                    var test=new RoomTravel();var sample=pose(0,mode);
                    if(mode!=1)test.UpdatePeer(pose(mode==12?-1600:-500,0));
                    if(mode==13)test.UpdatePeer(pose(-100,3)); // moved and returned
                    test.UpdatePeer(sample);test.MatchSurface(mesh,now);
                    if(sample.Outline!=null||!sample.RailBody.SequenceEqual(sample.OccupiedBody))
                        throw new Exception("Belirsiz sırtta kutu açıldı "+mode);
                    guarded++;
                }
                var drift=new RoomTravel();drift.UpdatePeer(pose(-500,0));var shifted=pose(-100,14);
                drift.UpdatePeer(shifted);drift.MatchSurface(mesh,now);
                if(shifted.RailBody.SequenceEqual(shifted.OccupiedBody))throw new Exception("Hücre içi kayma");
                var beyond=pose(0,15);drift.UpdatePeer(beyond);drift.MatchSurface(mesh,now);
                if(!beyond.RailBody.SequenceEqual(beyond.OccupiedBody))throw new Exception("Küçük kaymalar birikti");
                foreach(double excess in new[]{.25,.75}){
                    var boundary=new RoomTravel();
                    boundary.UpdatePeer(pose(-500,0));var current=pose(0,0);boundary.UpdatePeer(current);
                    var extended=new WireScene{Session=mesh.Session,At=mesh.At,Group=mesh.Group,
                        Vertices=mesh.Vertices.ToArray(),Indices=mesh.Indices};
                    for(int i=1;i<=2;i++)extended.Vertices[i].X=at(154,0).X+sign*excess;
                    extended.Outline=PeerSilhouette.Project(extended);
                    boundary.MatchSurface(extended,now);
                    var lip=at(154,15)+new Vector(sign*.125,0);
                    if(current.RailBody.Any(r=>r.Contains(lip))!=(excess==.25)||
                        current.OccupiedBody.Any(r=>r.Contains(lip))||current.Outline!=null)
                        throw new Exception("Piksel altı temas ile yer değiştiren baş karıştı");
                    lips++;
                }
            }
            Check(valid==18,"Değişen başta iki yönde üç ölçekte doğrulanan sırt yüzeyi korundu, tekrar okuma sınırı değiştirmedi");
            Check(walking==6,"Yerel adım boş köşeyi geçti ve ölçülen sırtta durdu, niyet ve rastgelelik durumu korundu");
            Check(guarded==78,"Havada, açık kanatta, eksik veya kesintili ölçümde, oturum, dayanak ve yön değişiminde tam sınır korundu");
            Check(lips==12,"Yarım pikselin içindeki ölçülü kenar tutuldu, daha uzak baş yüzeyi taşınmadı");
            Check(pending==6,"Pozdan önce gelen yüzey mevcut aralığı daraltabiliyor, açamıyor ve eski ölçümün süresini uzatmıyor");
        }
    }
}
