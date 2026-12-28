using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows;
using Drawing=System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        static Drawing.Rectangle ScreenBox(AviaryScene scene,Rect bounds)
        {
            var a=scene.PointToScreen(bounds.TopLeft);
            var b=scene.PointToScreen(bounds.BottomRight);
            return Drawing.Rectangle.FromLTRB((int)Math.Floor(a.X),(int)Math.Floor(a.Y),
                (int)Math.Ceiling(b.X),(int)Math.Ceiling(b.Y));
        }

        static void VentGeometryChecks(string folder)
        {
            var bird=MaleAtYears(7);
            var scene=new AviaryScene{Width=490,Height=268};
            var window=new Window{Content=scene,Width=510,Height=310,Left=30,Top=30,
                Opacity=0,ShowActivated=false,ShowInTaskbar=false};
            var utc=new DateTime(2026,12,11,17,0,0,DateTimeKind.Utc);
            var presence=new HabitatPresence(folder);
            string path=Path.Combine(folder,"jako.json");
            try{
                window.Show();window.UpdateLayout();scene.Pose(bird);
                var eyes=scene.ReadEyes();
                var vent=scene.VentOnDesktop(eyes).Value;
                var projected=scene.PointToScreen(scene.VentOnScreen());
                Check((projected-new Point(vent.X,vent.Y)).Length<1,
                    "Kloaka yer iminin P3D1 izdüşümü çizim motorunun ekran noktasına bir piksel içinde eşit");
                var shift=new Vector(60,12);
                scene.ComposeLocal(shift);
                var local=scene.VentOnDesktop(scene.ReadEyes()).Value;
                var dpi=PresentationSource.FromVisual(scene).CompositionTarget.TransformToDevice.M11;
                Check((local-vent-new System.Windows.Media.Media3D.Vector3D(shift.X*dpi,shift.Y*dpi,0)).Length<1,
                    "Yerel gövde kayması üç boyutlu yer imine bir kez uygulanıyor");
                scene.MobileView();scene.ComposeMobile(shift,new Rect(-100,0,640,268));
                var mobile=scene.VentOnDesktop(scene.ReadEyes()).Value;
                Check((mobile-local).Length<1,"Ayrı uçuş görünümüne geçince yer imi kaymıyor");
                scene.ComposeLocal(new Vector());
                double foodDepth,waterDepth;
                var food=scene.BowlRim(false,out foodDepth);var water=scene.BowlRim(true,out waterDepth);
                presence.Publish(bird,ScreenBox(scene,scene.BirdBounds()),scene.PointToScreen(scene.BranchTip(false)),
                    scene.PointToScreen(scene.BranchTip(true)),dpi,scene.VisiblePose,utc,food,water,
                    scene.ContactParts().Select(r=>ScreenBox(scene,r)).ToArray(),foodDepth,waterDepth,vent);
                var observed=NeighbourHabitat.Read(path,"fixture-reader",utc);
                Check(observed!=null&&observed.Vent.HasValue&&(observed.Vent.Value-vent).Length<1e-8&&
                    observed.Measured&&observed.Session==presence.Session,
                    "Yayıncı ile okuyucu aynı oturumda üç ekseni ve gövde parçalarını koruyor");
                Check(NeighbourHabitat.Read(path,bird.Id,utc)==null&&NeighbourHabitat.Read(path,"other",utc.AddSeconds(3.001))==null&&
                    NeighbourHabitat.Read(path,"other",utc.AddMilliseconds(-1))==null,
                    "Kendi, bayat veya gelecek zamanlı yayından yer imi alınmıyor");
                var json=new JavaScriptSerializer();
                var data=(Dictionary<string,object>)json.DeserializeObject(File.ReadAllText(path));
                Check(!data.ContainsKey("motivation")&&!data.ContainsKey("reproduction")&&!data.ContainsKey("gonadalActivity")&&
                    !data.ContainsKey("pairInterest"),"Yerel üreme durumu ortak gözlem paketine yazılmıyor");
                string changed=Path.Combine(folder,"variant.json");
                data["id"]="geometry-fixture";
                data["session"]="8cd0e0506d25412b9301b0cc8f04453a";
                long stamp=NeighbourHabitat.Milliseconds(utc);
                foreach(var invalid in new[]{new VentInterval(presence.Session,stamp,stamp),
                    new VentInterval(presence.Session,stamp-500,stamp+1),new VentInterval(presence.Session,stamp-2200,stamp-1500),
                    new VentInterval((string)data["session"],stamp-500,stamp),new VentInterval("",stamp-500,stamp)}){
                    data["ventContact"]=invalid.Wire();
                    File.WriteAllText(changed,json.Serialize(data));
                    var read=NeighbourHabitat.Read(changed,bird.Id,utc);
                    Check(read!=null&&read.Vent.HasValue&&read.Contact==null,
                        "Geçersiz temas aralığı v1 gövdesini ve yer imini koruyarak eleniyor");
                }
                data.Remove("ventContact");
                data["vent"]=new{x=vent.X,y=vent.Y,z=vent.Z+40};
                File.WriteAllText(changed,json.Serialize(data));
                var depth=NeighbourHabitat.Read(changed,bird.Id,utc);
                var motivation=bird.Reproduction.Motivation(bird);
                var action=bird.Action;
                bird.Room.UpdatePeer(depth);
                Check(depth.Vent.HasValue&&Near((depth.Vent.Value-vent).Length,40)&&
                    bird.Attention.Flock.PairInterest==0&&bird.Action==action&&
                    bird.Reproduction.Motivation(bird)==motivation,
                    "Aynı ekrandaki iki noktanın derinlik farkı korunuyor, paket yaklaşma veya eşleşme üretmiyor");
                foreach(object bad in new object[]{null,"near",new{x=vent.X,y=vent.Y},new{x=vent.X,y=vent.Y,z=17000},
                    new{x=vent.X+5000,y=vent.Y,z=vent.Z}}){
                    data["vent"]=bad;
                    File.WriteAllText(changed,json.Serialize(data));
                    var read=NeighbourHabitat.Read(changed,"other",utc);
                    Check(read!=null&&read.Measured&&!read.Vent.HasValue,"Geçersiz yer imi sağlam v1 gövdesini etkilemiyor");
                }
                data.Remove("vent");
                File.WriteAllText(changed,json.Serialize(data));
                var old=NeighbourHabitat.Read(changed,"other",utc);
                Check(old!=null&&!old.Vent.HasValue,"Eski v1 dosyasından temas veya konum türetilmiyor");
                var legacyFolder=Path.Combine(folder,"without-landmark");
                var legacyPublisher=new HabitatPresence(legacyFolder);
                legacyPublisher.Publish(bird,ScreenBox(scene,scene.BirdBounds()),projected,projected+new Vector(50,0),
                    dpi,scene.VisiblePose,utc);
                var legacyPacket=(Dictionary<string,object>)json.DeserializeObject(File.ReadAllText(Path.Combine(legacyFolder,"jako.json")));
                Check(!legacyPacket.ContainsKey("vent"),"Ölçüm bulunmadığında yayıncı isteğe bağlı alanı çıkarıyor");
            }finally{window.Close();}
        }
    }
}
