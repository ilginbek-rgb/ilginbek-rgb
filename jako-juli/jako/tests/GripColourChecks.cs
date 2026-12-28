using System;
using System.Linq;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static SpatialFrame GripSurfaceView(DateTime at,Point3D palm,int rgb,bool covered=false,double closed=0){
            var eyes=new EyePose(new Point3D(-.13,1.2,0),new Point3D(.13,1.2,0),new Vector3D(0,0,1),0,closed){
                LeftPalm=palm,PixelsPerUnit=96
            };
            double y=PerchSurface.Surface(0,0).Y;
            var mesh=new MeshFrame(at);
            Action<int,double,int> surface=(kind,height,colour)=>mesh.Parts.Add(new MeshPart{
                Kind=kind,Colours=Enumerable.Repeat(colour,4).ToArray(),Indices=new[]{0,1,2,2,3,0},
                Points=new[]{new Point3D(-.3,height,-.12),new Point3D(.3,height,-.12),
                    new Point3D(.3,height,.12),new Point3D(-.3,height,.12)}
            });
            surface(2,y,rgb);
            if(covered)surface(1,y+.15,0x269911);
            return new SpatialRetina(eyes,at).Observe(new RetinalField(32,18,RetinalAim.Centre,at),mesh,null,null);
        }

        static GripColour GripBlinkSeries(DateTime at,int evenColour,int oddColour){
            var foot=new FootPose{X=-.105,Grip=1,Load=1};
            var room=new RoomTravel();var field=new GripColour();
            var baseline=Enumerable.Repeat(.5,GripMemory.Pads).ToArray();
            var predicted=new double[GripMemory.Pads];var actual=new double[GripMemory.Pads];
            for(int step=0;step<12;step++){
                var stamp=at.AddMilliseconds(500*step);
                bool odd=step%2==1;
                for(int pad=0;pad<actual.Length;pad++)actual[pad]=(pad%2==1)==odd?.65:.35;
                var frame=GripSurfaceView(stamp,foot.Palm,odd?oddColour:evenColour,false,step/20.0);
                GripTone tone;
                if(!GripTone.Read(frame,stamp,room,foot,0,out tone))throw new Exception("Görünür dal ölçülemedi");
                field.Predict(tone,baseline,predicted);
                field.Learn(tone,baseline,predicted,actual);
            }
            return field;
        }

        static void GripBlinkEvidence(DateTime at){
            // A grey-only grid would miss the error. The same rounding in all
            // three channels always leaves the two colour contrasts at zero.
            int[] levels={32,96,160,224};
            int affected=0;long comparisons=0;
            foreach(int r in levels)foreach(int g in levels)foreach(int b in levels){
                int rgb=(r<<16)|(g<<8)|b;
                var field=GripBlinkSeries(at,rgb,rgb);
                comparisons+=field.Compared;
                if(field.Sightings!=12||!field.Valid(12)||field.Variation!=0||field.Links.Any(v=>v!=0))affected++;
            }
            var changing=GripBlinkSeries(at,0xA5532D,0x2D53A5);
            Console.WriteLine("    64 sabit renk / dönüşümlü iki renk için karşılaştırma {0} / {1}",comparisons,changing.Compared);
            Check(comparisons==0&&affected==0,
                "64 sabit renkte 12 göz kapağı açıklığı sahte renk ve basınç ilişkisi oluşturmuyor");
            Check(changing.Compared==11&&changing.Variation>0&&changing.Links.Any(v=>v!=0),
                "Aynı açıklıklarda gerçekten değişen dal rengi dokunma belleğine ulaşıyor");
            var foot=new FootPose{X=-.105,Grip=1,Load=1};var room=new RoomTravel();
            GripTone sample;
            Func<int,double,bool> visible=(rgb,closure)=>GripTone.Read(
                GripSurfaceView(at,foot.Palm,rgb,false,closure),at,room,foot,0,out sample);
            Check(visible(0x060606,0)&&!visible(0x060606,.5)&&visible(0x070707,.5)&&!visible(0xFFFFFF,.56),
                "Renk düzeltmesi alınan ışığın alt sınırını veya göz kapanma sınırını aşamıyor");
            SharedBlinkEvidence(at);
        }

        static void SharedBlinkEvidence(DateTime at){
            var foot=new FootPose{Grip=1,Load=1,RemoteWeight=1,RemoteRadius=.085};
            var centre=EyeSample(0).Desktop;
            var peer=new NeighbourHabitat{Session="peer",Radius=6,Opacity=1,
                Left=centre+new System.Windows.Vector(-40,0),Right=centre+new System.Windows.Vector(40,0)};
            var room=new RoomTravel{Abroad=true,Peer=peer};
            double x=peer.Left.X,y=peer.Left.Y;
            var mesh=new WireScene{Session=peer.Session,At=at,PerchY=y,
                Vertices=new[]{new Point3D(x,y,0),new Point3D(x+80,y,0),
                    new Point3D(x+80,y+12,0),new Point3D(x,y+12,0)},
                Group=new byte[]{2,2,2,2},Indices=new int[]{0,1,2,0,2,3},
                Colours=new[]{0x6F371D,0xCE884D,0x684B26,0xE09A62}};
            Func<double,SpatialFrame> render=closed=>{
                var eye=EyeSample(0,0,closed);eye.EyeDepth=-1;eye.LeftPalm=foot.Palm;
                return new SpatialRetina(eye,at).Observe(new RetinalField(32,18,RetinalAim.Centre,at),null,mesh,null,null,peer);
            };
            var clear=render(0);var dim=render(.55);
            int k=clear.Supports.Single().ColourPatch;
            GripTone a,b;DateTime source;
            Check(k>=0&&clear.Bgr[4*k+2]!=clear.Bgr[4*(k+SpatialFrame.W)+2]&&
                GripTone.Read(clear,at,room,foot,0,out a)&&GripTone.Read(dim,at,room,foot,0,out b,out source)&&
                source==at&&a.RedGreen==b.RedGreen&&a.BlueYellow==b.BlueYellow,
                "Ortak dalın farklı tonlardaki beş noktası kısık gözde de aynı renk oranlarını ve kaynak zamanını veriyor");
        }

        static void GripSightChecks(string dir){
            GripBlinkEvidence(CameraEpoch);
            var b=Fresh();var foot=new FootPose{X=-.105,Grip=1,Load=1};
            var at=CameraEpoch;var frame=GripSurfaceView(at,foot.Palm,0xCA6633);
            var dim=GripSurfaceView(at,foot.Palm,0xCA6633,false,.4);
            var hidden=GripSurfaceView(at,foot.Palm,0xCA6633,true);
            var shut=GripSurfaceView(at,foot.Palm,0xCA6633,false,.8);
            GripTone a,z;
            Check(GripTone.Read(frame,at,b.Room,foot,0,out a)&&GripTone.Read(dim,at,b.Room,foot,0,out z)&&
                a.RedGreen>0&&Math.Abs(a.RedGreen-z.RedGreen)<.01&&Math.Abs(a.BlueYellow-z.BlueYellow)<.01,
                "Aynı yüzeyin renk kanalları göz kapağıyla ışık azalınca kararlı kalıyor");
            Check(!GripTone.Read(hidden,at,b.Room,foot,0,out z)&&!GripTone.Read(shut,at,b.Room,foot,0,out z)&&
                !GripTone.Read(frame,at.AddSeconds(.3),b.Room,foot,0,out z)&&!GripTone.Read(frame,at,b.Room,foot,1,out z),
                "Örtülü yüzey, kapanan göz, eski kare ve yanlış ayak görsel ipucu sağlamıyor");
            foot.X+=.1;
            Check(!GripTone.Read(frame,at,b.Room,foot,0,out z),"Gözün ölçümünden sonra yer değiştiren taban eski görüntüyle eşleşmiyor");
            GripSightTiming();
            GripSightPeer();
            SharedGripTiming();
            SharedGripFlank();
            SplitGripColour();
            GripContextChecks(dir);
            DirectionalGripColour(System.IO.Path.Combine(dir,"tutus-renk-yayilimi"));

            var single=GripColourRun(0,dir);
            var direct=GripColourRun(1,dir);var reversed=GripColourRun(2,dir);
            var shuffled=GripColourRun(3,dir);var hiddenRate=GripColourRun(4,dir);
            var changed=GripColourRun(5,dir);
            Console.WriteLine("    Ayrı görsel ipucu olmayan / düzenli / ters / bağımsız / örtülü / değişen tutuş hatası {0:F5} / {1:F5} / {2:F5} / {3:F5} / {4:F5} / {5:F5}",
                single,direct,reversed,shuffled,hiddenRate,changed);
            Check(single>.005&&direct<.3*single&&reversed<.3*single&&changed<.4*single,
                "Aynı basıncın iki sonucunu ayıran renk ilişkisi iki yönde de öğreniliyor ve sonradan değişebiliyor");
            Check(Near(single,hiddenRate)&&shuffled>.75*single&&shuffled<1.25*single,
                "Gizli renk ve sonucu öngörmeyen görüntü sahte bir aktarım kazancı sağlamıyor");
        }

        static void DirectionalGripColour(string dir){
            var baseline=Enumerable.Repeat(.5,GripMemory.Pads).ToArray();
            var actual=new double[GripMemory.Pads];var raw=new double[GripMemory.Pads];
            int along=0,outside=0,expanded=0;
            for(int angle=0;angle<180;angle+=15)foreach(int sign in new[]{-1,1}){
                double rad=Math.PI*angle/180,cs=Math.Cos(rad),sn=Math.Sin(rad);
                Func<double,double,GripTone> tone=(x,y)=>new GripTone{RedGreen=cs*x-sn*y,BlueYellow=sn*x+cs*y};
                var colour=new GripColour();
                Action<GripColour,int,bool> train=(memory,count,wide)=>{
                    for(int i=0;i<count;i++){
                        double x=i%2==0?.24:-.24;
                        var t=tone(x,wide?(i%4<2?.17:-.17):0);
                        memory.Predict(t,baseline,raw);
                        for(int k=0;k<actual.Length;k++)actual[k]=.5+(k%2==0?x:-x);
                        memory.Learn(t,baseline,raw,actual);
                    }
                };
                train(colour,128,false);
                var novel=tone(sign*.15,.16);
                var old=(double[])colour.Links.Clone();
                var low=colour.Predict(novel,baseline,raw);
                // The raw estimate stays available for the next update.
                // Only its contribution to this step is attenuated.
                if(low<.08&&sign*(raw[0]-.5)>.13&&colour.Valid(128))outside++;
                if(colour.Predict(tone(sign*.15,.005),baseline,raw)>.98&&
                    colour.Links.SequenceEqual(old)&&colour.Sightings==128&&colour.Compared==127)along++;
                if(angle==45&&sign==1){
                    var b=Fresh();var map=b.Mind.Travel.Grips[0];map.Transfers=128;
                    map.Fields.Add(new GripMemory.Field{Samples=128,Centre=baseline,Result=baseline,Colour=colour});
                    var store=new Store(dir);store.Save(b);
                    var restored=Store.Read(store.FileName).Mind.Travel.Grips[0].Fields.Single().Colour;
                    bool same=Near(restored.Predict(novel,baseline,raw),low)&&restored.Cross==colour.Cross&&
                        restored.RedVariance==colour.RedVariance&&restored.BlueVariance==colour.BlueVariance;
                    restored.Cross=-1;bool invalid=!restored.Valid(128);
                    restored.Cross=colour.Cross;restored.RedVariance=restored.Variation;
                    invalid&=!restored.Valid(128);restored.RedVariance=double.NaN;
                    Check(same&&invalid&&!restored.Valid(128),
                        "Kayıt renk yayılımını koruyor, olanaksız ortak değişim ve toplamı aşan yayılım reddediliyor");

                    var doc=System.Xml.Linq.XDocument.Load(store.FileName);
                    var node=doc.Descendants("Colour").Single(n=>n.Element("PressureLoss")!=null);
                    foreach(string part in new[]{"RedVariance","BlueVariance","Cross"})node.Element(part).Remove();
                    doc.Save(store.FileName);
                    var legacy=Store.Read(store.FileName).Mind.Travel.Grips[0].Fields.Single().Colour;
                    double before=legacy.Predict(novel,baseline,raw);
                    bool prior=legacy.Links.SequenceEqual(old)&&legacy.Sightings==128&&legacy.Compared==127;
                    train(legacy,192,false);
                    Check(before>.98&&legacy.Predict(novel,baseline,raw)<.12&&legacy.Valid(320)&&
                        prior&&legacy.Predict(tone(.15,0),baseline,raw)>.98,
                        "Eski kayıtta renk yönü uydurulmuyor, yeni tutuşlar güveni yalnız ölçülen doğrultuda koruyor");
                }
                train(colour,96,true);
                if(colour.Predict(novel,baseline,raw)>.98&&colour.Valid(224))expanded++;
            }
            Check(outside==24,"24 yönde dar renk dağılımının dışındaki yeni ton ilk adımın basınç tahminine az katılıyor");
            Check(along==24&&expanded==24,"Yakın tonlara aktarım sürüyor, yeni renk yönü yeterince ölçüldüğünde de güven kazanıyor");
        }

        static void GripSightTiming(){
            var b=Fresh();var soles=b.Attention.Soles;var pose=new BirdMotion();
            var a=pose.Feet[0];var z=pose.Feet[1];
            a.X=-.105;z.X=.105;a.Grip=1;
            Action<int,bool,bool> observe=(tick,lift,image)=>{
                b.Fraction=tick*.02;var utc=CameraEpoch.AddMilliseconds(20*tick);
                a.Load=lift?1:.5;z.Load=lift?0:.5;z.Grip=lift?0:1;z.Lift=lift?.09:0;
                if(image)b.Mind.Vision.Spatial.Receive(GripSurfaceView(utc,a.Palm,0xCC6633),utc);
                soles.Observe(b,pose,utc);
            };
            observe(0,false,false);observe(1,true,true);observe(2,false,false);
            observe(3,true,false);observe(4,false,false);
            var map=b.Mind.Travel.Grips[1];
            Check(map.Transfers==2&&map.Fields.Single().Colour.Sightings==1&&
                map.Sequences.Sum(g=>g.Context==null?0:g.Context.Sightings)==1,
                "Aynı kare ikinci bir basınç aktarımını yeniden görsel kanıt saydırmıyor");
            observe(5,true,true);b.Room.Blocked=true;observe(6,true,false);
            b.Room.Blocked=false;observe(7,false,false);observe(8,true,false);observe(9,false,false);
            Check(map.Transfers==3&&map.Fields.Single().Colour.Sightings==1&&
                map.Sequences.Sum(g=>g.Context==null?0:g.Context.Sightings)==1,
                "Dayanak kesilince bekleyen eşleşme düşüyor ve eski kare tekrar kullanılmıyor");
        }

        static void GripSightPeer(){
            var b=Fresh();var frame=SupportView(1,9,1,meshTime:1);
            var eye=frame.Eyes;eye.EyeDepth=-1;
            var f=new FootPose{Grip=1,Load=1,RemoteWeight=1,RemoteRadius=.085};
            eye.LeftPalm=f.Palm;
            var perch=new NeighbourHabitat{Session="peer",Radius=5,Opacity=1,
                Left=eye.Desktop+new System.Windows.Vector(-10,0),
                Right=eye.Desktop+new System.Windows.Vector(10,0)};
            frame.Supports=PerchSight.FromRetina(frame,perch,9,null,frame.At).ToArray();
            b.Room.Abroad=true;b.Room.Peer=perch;
            GripTone tone;
            bool matched=GripTone.Read(frame,frame.At,b.Room,f,0,out tone);
            frame.MeshSession="old";
            Check(matched&&tone.RedGreen<0&&!GripTone.Read(frame,frame.At,b.Room,f,0,out tone),
                "Paylaşılan dalda yalnız güncel yüzeye ait görünür renk hesaba giriyor");
            frame.MeshSession=perch.Session;
            Func<int,int,bool> read=(delay,skew)=>{
                frame.MeshAt=frame.At.AddMilliseconds(-delay);
                foreach(var run in frame.Supports)run.Captured=frame.MeshAt.AddMilliseconds(skew);
                return GripTone.Read(frame,frame.At.AddMilliseconds(100),b.Room,f,0,out tone);
            };
            Check(read(150,0)&&!read(151,0)&&!read(-1,0)&&!read(20,1),
                "Ortak dal renginde kaynak ile taban arasında toplam 250 ms geçerli, ileri veya uyuşmayan zaman geçersiz");
            var home=new FootPose{Grip=1,Load=1};
            var local=GripSurfaceView(frame.At,home.Palm,0xCC6633);
            local.HasMesh=true;local.MeshSession=perch.Session;local.MeshAt=local.PeerAt=local.At.AddMilliseconds(-500);
            DateTime stamp;
            Check(GripTone.Read(local,local.At,new RoomTravel(),home,0,out tone,out stamp)&&stamp==DateTime.MinValue,
                "Aynı görüşte beklemiş bir dış yüzey yerel dalın yeni renk ölçümünü engellemiyor");
        }

        static void SharedGripTiming(){
            var b=Fresh();var soles=b.Attention.Soles;var pose=new BirdMotion();
            var action=b.Action;int seed=b.Seed;
            foreach(var f in pose.Feet){
                f.X=f.RightSide?.105:-.105;f.RemoteWeight=1;f.RemoteLeft=-1;f.RemoteRight=1;
                f.RemoteRadius=.065;f.Grip=1;f.Load=.5;
            }
            b.Room.Abroad=true;int tick=0;
            Func<int,DateTime> time=ms=>{
                b.Fraction=ms*.001;return CameraEpoch.AddSeconds(1).AddMilliseconds(ms);
            };
            soles.Observe(b,pose,time(0));
            Action<int,string,int,bool,int> pair=(side,session,source,interrupt,expected)=>{
                var anchor=pose.Feet[1-side];var moving=pose.Feet[side];
                anchor.Load=1;moving.Load=moving.Grip=0;moving.Lift=.09;
                var now=time(tick+10);
                var frame=SupportView(1+(tick+10)*.001,9,1,meshTime:1+source*.001,session:session);
                var eye=frame.Eyes;eye.EyeDepth=-1;
                if(side==1)eye.LeftPalm=anchor.Palm;else eye.RightPalm=anchor.Palm;
                var peer=new NeighbourHabitat{Session=session,Radius=5,Opacity=1,
                    Left=eye.Desktop+new System.Windows.Vector(-10,0),Right=eye.Desktop+new System.Windows.Vector(10,0)};
                b.Room.Peer=peer;
                frame.Supports=PerchSight.FromRetina(frame,peer,9,null,frame.MeshAt).ToArray();
                if(!b.Mind.Vision.Spatial.Receive(frame,now))throw new Exception("Görüş aktarımı eksik");
                soles.Observe(b,pose,now);
                if(interrupt){
                    b.Room.Blocked=true;soles.Observe(b,pose,time(tick+15));b.Room.Blocked=false;
                }
                anchor.Load=moving.Load=.5;moving.Lift=0;moving.Grip=1;
                tick+=20;soles.Observe(b,pose,time(tick));
                var grip=b.Mind.Travel.Grips[side];
                if(grip.Fields.Sum(f=>f.Colour==null?0:f.Colour.Sightings)!=expected||
                    grip.Sequences.Sum(g=>g.Context==null?0:g.Context.Sightings)!=expected)
                    throw new Exception("Ortak dal ölçümü yinelendi veya kayboldu · "+tick+" / "+session);
            };
            pair(0,"A",0,false,1);pair(1,"A",0,false,1);
            pair(0,"A",0,false,1);pair(0,"A",-1,false,1);
            pair(0,"A",35,false,2);pair(0,"B",35,false,3);pair(0,"A",35,false,3);
            pair(0,"A",130,true,3);pair(0,"A",130,false,3);pair(0,"A",180,false,4);
            var left=b.Mind.Travel.Grips[0];var right=b.Mind.Travel.Grips[1];
            Check(left.Transfers==8&&right.Transfers==1&&left.Valid()&&right.Valid()&&b.Action==action&&b.Seed==seed,
                "Ortak renk tekrarında dokuz tamamlanmış basınç aktarımı iki ayakta korunuyor");
            Check(left.Fields.Single().Colour.Sightings==4&&right.Fields.Single().Colour.Sightings==1,
                "Ortak ölçüm her ayakta bir kez sayılıyor, saat gerilemesi, oturum dönüşü ve kesinti tekrar kanıt üretmiyor");
        }

        static void SharedGripFlank(){
            int paths=0;
            foreach(int side in new[]{0,1})foreach(int scale in new[]{70,105,150})
            foreach(string mode in new[]{"visible","thin","depth","session"}){
                var b=Fresh();var soles=b.Attention.Soles;var pose=new BirdMotion();
                var action=b.Action;int seed=b.Seed;
                var anchor=pose.Feet[1-side];var moving=pose.Feet[side];
                foreach(var f in pose.Feet){
                    f.X=f.RightSide?.105:-.105;f.RemoteWeight=1;f.RemoteLeft=-1;f.RemoteRight=1;
                    f.RemoteRadius=.065;f.Grip=1;f.Load=.5;
                }
                var eye=EyeSample(0);eye.EyeDepth=-1;eye.PixelsPerUnit=scale;
                var peer=new NeighbourHabitat{Session="peer",Radius=6,Opacity=1,
                    Left=eye.Desktop+new System.Windows.Vector(-40,0),Right=eye.Desktop+new System.Windows.Vector(40,0)};
                b.Room.Abroad=true;b.Room.Peer=peer;
                var at=CameraEpoch;
                soles.Observe(b,pose,at);
                anchor.Load=1;moving.Load=moving.Grip=0;moving.Lift=.09;
                if(side==1)eye.LeftPalm=anchor.Palm;else eye.RightPalm=anchor.Palm;
                b.Fraction=.04;at=at.AddMilliseconds(40);
                // Place the top exactly on a pixel edge, so its upper neighbour
                // sees air. A patch on the vertical face can still be coherent.
                double z=mode=="depth"?scale:0,y=peer.Left.Y+.30*z;
                double h=mode=="thin"?.84*scale/SpatialRetina.Focal:12;
                var mesh=new WireScene{Session=peer.Session,At=at,PerchY=peer.Left.Y,
                    Vertices=new[]{new Point3D(peer.Left.X,y,z),new Point3D(peer.Right.X,y,z),
                        new Point3D(peer.Right.X,y+h,z),new Point3D(peer.Left.X,y+h,z)},
                    Group=new byte[]{2,2,2,2},Indices=new int[]{0,1,2,0,2,3},Colours=Enumerable.Repeat(0xDD4512,4).ToArray()};
                var frame=new SpatialRetina(eye,at).Observe(new RetinalField(32,18,RetinalAim.Centre,at),null,mesh,null,null,peer);
                if(mode=="session")frame.MeshSession="old";
                if(!b.Mind.Vision.Spatial.Receive(frame,at)||frame.Pixels[9]==0)throw new Exception("Dal görüntüsü eksik");
                if(mode=="visible"||mode=="thin"){
                    var run=frame.Supports.Single();
                    if(!Near(run.GazeDistance,0)||run.GazePoint!=eye.Desktop||run.Start>.05||run.End<.95)
                        throw new Exception("Renk örneği görülen tutuş çizgisini değiştirdi");
                }
                for(int i=0;i<4;i++)soles.Observe(b,pose,at);
                anchor.Load=moving.Load=.5;moving.Lift=0;moving.Grip=1;moving.RemoteRadius=.115;
                b.Fraction=.08;soles.Observe(b,pose,at.AddMilliseconds(40));
                var grip=b.Mind.Travel.Grips[side];var colour=grip.Fields.Single().Colour;
                if(grip.Transfers!=1||!grip.Valid()||action!=b.Action||seed!=b.Seed||
                    (mode=="visible"?(colour==null||colour.Sightings!=1||colour.RedGreen<.4):colour!=null))
                    throw new Exception("Görsel kanıt ile ayak teması uyuşmadı · "+side+" / "+scale+" / "+mode);
                paths++;
            }
            Check(paths==24,"24 ortak dal tutuşunda görünür yan yüz renk sağlıyor, ince iz, yanlış derinlik ve eski oturum sağlamıyor");
        }

        static void SplitGripColour(){
            var frame=SupportView(1,9,1,meshTime:1);
            var eyes=frame.Eyes;eyes.EyeDepth=-1;eyes.PixelsPerUnit=SpatialRetina.Focal;
            var peer=new NeighbourHabitat{Session="peer",Radius=6,Opacity=1,
                Left=eyes.Desktop+new System.Windows.Vector(-36,0),Right=eyes.Desktop+new System.Windows.Vector(36,0)};
            var foot=new FootPose{Grip=1,Load=1,RemoteWeight=1,RemoteRadius=.085};
            eyes.LeftPalm=foot.Palm;
            var room=new RoomTravel{Abroad=true,Peer=peer};
            // Green reaches closer to fixation as a hairline, but its nearest
            // measurable patch is farther away than the red patch.
            for(int y=75;y<105;y++)for(int x=134;x<186;x++){
                int k=y*SpatialFrame.W+x;
                if(x>=164){frame.Bgr[4*k+1]=0;frame.Bgr[4*k+2]=180;}
                else if(x>=160||x>145&&y!=90)frame.Source[k]=8;
            }
            frame.Supports=PerchSight.FromRetina(frame,peer,9,null,frame.At).OrderBy(p=>p.GazeDistance).ToArray();
            GripTone first,second;
            bool a=GripTone.Read(frame,frame.At,room,foot,0,out first);
            Array.Reverse(frame.Supports);
            bool z=GripTone.Read(frame,frame.At,room,foot,0,out second);
            Check(frame.Supports.Length==2&&frame.Supports.All(s=>s.ColourPatch>=0)&&a&&z&&
                first.RedGreen>.9&&Near(first.RedGreen,second.RedGreen),
                "Örtülü dalda en yakın ölçülebilir renk parçası iki tarama sırasında da aynı kalıyor");
        }

        static double GripColourRun(int mode,string dir){
            var b=Fresh();int seed=b.Seed;var action=b.Action;
            var pose=new BirdMotion();var a=pose.Feet[0];var z=pose.Feet[1];
            var soles=b.Attention.Soles;var map=b.Mind.Travel.Grips[1];
            int sample=0;var stamp=CameraEpoch;
            Action advance=()=>{
                sample++;b.Time=120+sample/25;b.Fraction=.04*(sample%25);stamp=CameraEpoch.AddMilliseconds(40*sample);
            };
            var outcomes=new Random(7319);var colours=new Random(1245);
            double total=0;
            for(int n=0;n<128;n++){
                bool far=outcomes.Next(2)==1;
                bool red=mode==2||mode==5&&n>=64?!far:mode==3?colours.Next(2)==1:far;
                a.X=-.105;z.X=.105;a.Load=z.Load=.5;a.Grip=z.Grip=1;z.Lift=0;
                advance();soles.Observe(b,pose,stamp);
                a.Load=1;z.Lift=.09;z.Grip=z.Load=0;advance();
                if(mode!=0){
                    var f=GripSurfaceView(stamp,a.Palm,red?0xE65A14:0x145AE6,mode==4);
                    if(!b.Mind.Vision.Spatial.Receive(f,stamp))throw new Exception("Test karesi göze ulaşmadı");
                }
                soles.Observe(b,pose,stamp);
                for(int k=0;k<4;k++)soles.Observe(b,pose,stamp);
                var before=soles.Expected(1,0,0);
                // Change only after lift-off. A later image cannot rewrite
                // the prediction or supply the feature used for this pair.
                advance();
                if(mode==1)b.Mind.Vision.Spatial.Receive(GripSurfaceView(stamp,a.Palm,0x116666),stamp);
                soles.Observe(b,pose,stamp);
                if(before!=soles.Expected(1,0,0))throw new Exception("Kalkıştan sonraki renk tahmini değiştirdi");
                a.Load=z.Load=.5;z.Lift=0;z.Grip=1;z.X=far?.38:.105;
                advance();soles.Observe(b,pose,stamp);
                if(n>=96)total+=soles.RecentError(b.ObservationTime).Value;
            }
            var colour=map.Fields.Single().Colour;
            if(map.Transfers!=128||!map.Valid()||b.Action!=action||b.Seed!=seed||
                (mode==0||mode==4?colour!=null:colour==null||colour.Sightings!=128))
                throw new Exception("Adım ve görsel kanıt sayısı ya da karar durumu değişti");
            if(mode==1){
                var store=new Store(dir);store.Save(b);var loaded=Store.Read(store.FileName);
                var links=loaded.Mind.Travel.Grips[1].Fields.Single().Colour;
                Check(links.Links.SequenceEqual(colour.Links)&&links.Compared==colour.Compared&&
                    loaded.Mind.Vision.Spatial.Last==null&&!loaded.Attention.Soles.Current(loaded.ObservationTime),
                    "Renk ve basınç bağlantıları korunuyor, görüntü ve açık adım kayda alınmıyor");
                links.Sightings++;
                Check(!loaded.Mind.Travel.Valid(),"Gerçek tutuş sayısını aşan görsel kanıt reddediliyor");
            }
            return total/32;
        }
    }
}
