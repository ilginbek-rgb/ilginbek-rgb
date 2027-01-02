using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Media.Media3D;
using Windows.Graphics.Imaging;
using Windows.Media.FaceAnalysis;

namespace Tunek
{
    public static partial class Checks
    {
        static void RectifiedMotionClock(){
            RetinalReferenceReplacement();
            var origin=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            const int w=210,h=150;
            Func<int,double,double,TimeSpan?,EyeRoom> image=(shift,host,wall,device)=>{
                var at=origin.AddTicks((long)Math.Round(wall*TimeSpan.TicksPerSecond));
                var field=new RetinalField(w,h,RetinalAim.Centre,at){Acquired=host,CameraTime=device};
                Array.Copy(RetinalPattern(w,h,shift),field.Colour,field.Colour.Length);
                return EyeRoom.From(new SpatialRetina(EyeSample(0),at).Observe(field,null,null,null));
            };
            foreach(double host in new[]{500.0,3000000.25}){
                var start=TimeSpan.FromSeconds(10);
                foreach(string mode in new[]{"device","burst","lower","upper","too short","too long","duplicate","reverse",
                    "host stopped","wall stopped","host gap","wall gap","lost clock","new clock","fallback","early fallback"}){
                    double delivery=.22,wall=.22,duration=.12;TimeSpan? oldStamp=start,stamp=start.Add(TimeSpan.FromMilliseconds(120));
                    switch(mode){
                        case "burst":delivery=.008;break;
                        case "lower":duration=.04;stamp=start.Add(TimeSpan.FromTicks(400000));break;
                        case "upper":duration=.8;stamp=start.Add(TimeSpan.FromTicks(8000000));break;
                        case "too short":stamp=start.Add(TimeSpan.FromTicks(399999));break;
                        case "too long":stamp=start.Add(TimeSpan.FromTicks(8000001));break;
                        case "duplicate":stamp=start;break;
                        case "reverse":stamp=start.Add(TimeSpan.FromTicks(-1));break;
                        case "host stopped":delivery=0;break;
                        case "wall stopped":wall=0;break;
                        case "host gap":delivery=.81;break;
                        case "wall gap":wall=.91;break;
                        case "lost clock":stamp=null;break;
                        case "new clock":oldStamp=null;break;
                        case "fallback":oldStamp=stamp=null;duration=delivery=.04;break;
                        case "early fallback":oldStamp=stamp=null;delivery=.03999;break;
                    }
                    var earlier=image(0,host,0,oldStamp);var current=image(6,host+delivery,wall,stamp);
                    current.MotionAfter(earlier);var flow=current.Field.Flow;
                    bool expected=mode=="device"||mode=="burst"||mode=="lower"||mode=="upper"||mode=="fallback";
                    if(current.Field.HasPair!=expected||expected&&(flow.Count<3||flow.Any(v=>Math.Abs(v.Seconds-duration)>1e-8))||
                        !expected&&flow.Count!=0)throw new Exception("Oda hareketinin örnek saati · "+mode+" / "+host+" / "+flow.Count);
                    int count=flow.Count;current.MotionAfter(earlier);
                    if(flow.Count!=count)throw new Exception("Aynı kare çifti ikinci kez yön ekledi");
                    current.MotionAfter(null);
                    if(current.Field.HasPair||flow.Count!=0)throw new Exception("Kesinti önceki hareketi taşıdı");
                }
                Check(true,"16 zamanlama koşulunda görüşe ulaşan hareket kamera aralığını koruyor · "+host);
            }
        }
        static void RetinalReferenceReplacement(){
            const int w=210,h=150;
            Func<int,double,EyeRoom> image=(shift,host)=>{
                var at=CameraEpoch.AddSeconds(host);
                var field=new RetinalField(w,h,RetinalAim.Centre,at){Acquired=host};
                var data=RetinalPattern(w,h,shift,true);
                Array.Copy(data,field.Colour,data.Length);
                return EyeRoom.From(new SpatialRetina(EyeSample(0),at).Observe(field,null,null,null));
            };
            foreach(int shift in new[]{-6,-3,3,6}){
                var current=image(0,100);var same=image(0,99.9);var moving=image(shift,99.8);
                var fresh=image(0,100);fresh.MotionAfter(moving);
                var expected=fresh.Field.StationaryTexture.ToArray();
                current.MotionAfter(same);var stationary=current.Field.StationaryTexture.ToArray();
                if(stationary.Length<20||stationary.Length<=expected.Length||fresh.Field.Flow.Count<5)
                    throw new Exception("Testte sabit ve hareketli zemin ayırt edilemedi");
                current.MotionAfter(same);
                if(!current.Field.StationaryTexture.SequenceEqual(stationary))throw new Exception("Aynı kare çifti zemini iki kez doğruladı");
                current.MotionAfter(moving);
                if(!current.Field.StationaryTexture.SequenceEqual(expected)||!current.Field.Flow.SequenceEqual(fresh.Field.Flow))
                    throw new Exception("Önceki kare çiftinin sabit zemini yeni harekete karıştı");
                current.MotionAfter(null);
                if(current.Field.HasPair||current.Field.StationaryTexture.Count!=0||current.Field.Flow.Count!=0)
                    throw new Exception("Kesinti önceki kare çiftinin izini taşıdı");
                current.MotionAfter(same);
                if(!current.Field.StationaryTexture.SequenceEqual(stationary))throw new Exception("Zemin yeniden edinilemedi");
            }
            Check(true,"Dört kaymada sabit zemin yalnız geçerli kare çiftinden geliyor, tekrar, kesinti ve yeniden edinim bağımsız");
        }
        static void DelayedRoomEvidence(){
            FaceVisibilityOnDelivery();
            var sample=CoverFrame(100,0);
            foreach(string mode in new[]{"same view","new pose","slow detector","no view","stale pose","stale camera",
                "older pose","older camera","width changed","height changed","blink","no room"}){
                var latest=CoverFrame(101.6,0,0,mode=="blink"?1:0);
                var delivery=latest.At;
                switch(mode){
                    case "same view":latest=sample;delivery=sample.At;break;
                    case "new pose":latest=CoverFrame(100.12,0,12);latest.CameraAt=sample.CameraAt;delivery=latest.At;break;
                    case "no view":latest=null;break;
                    case "stale pose":delivery=latest.At.AddMilliseconds(751);break;
                    case "stale camera":latest.CameraAt=sample.CameraAt;break;
                    case "older pose":latest=CoverFrame(99.9,0);latest.CameraAt=sample.CameraAt;delivery=sample.At;break;
                    case "older camera":latest=CoverFrame(100.1,0);latest.CameraAt=sample.CameraAt.AddMilliseconds(-10);delivery=latest.At;break;
                    case "width changed":latest.RoomWidth*=2;break;
                    case "height changed":latest.RoomHeight*=2;break;
                    case "no room":latest.Pixels[7]=0;break;
                }
                bool accepted=mode=="same view"||mode=="new pose"||mode=="slow detector";
                Check(CameraSense.CanLocate(sample,latest,delivery)==accepted,
                    "Geciken algı sonucu güncel ve uyumlu oda koordinatlarında değerlendiriliyor · "+mode);
            }
        }
        static void FaceVisibilityOnDelivery(){
            const int w=160,h=144;
            var box=new Rectangle(40,32,80,80);var now=CameraEpoch;
            var camera=new RetinalField(w,h,RetinalAim.Centre,now);
            foreach(int yaw in new[]{-16,0,16})foreach(string mask in new[]{"clear","reference","mouth edge","one rim row","six rim rows","model margin","outside crop"}){
                var eyes=EyeSample(yaw);var frame=new SpatialRetina(eyes,now).Observe(camera,null,null,null);
                Action<int,int> hide=(x,y)=>{
                    var ray=new Vector3D((.5*w-x-.5)*1.82/w,(.5*h-y-.5)*1.82/w,1);
                    double f=SpatialRetina.Focal/Vector3D.DotProduct(ray,eyes.Forward);
                    int u=(int)(SpatialFrame.W*.5+f*Vector3D.DotProduct(ray,eyes.Right));
                    int v=(int)(SpatialFrame.H*.5-f*Vector3D.DotProduct(ray,eyes.Up));
                    int k=v*SpatialFrame.W+u;frame.Pixels[frame.Source[k]]--;frame.Source[k]=3;frame.Pixels[3]++;
                };
                if(mask=="reference"||mask=="mouth edge")
                    hide(box.X+(int)(box.Width*.455),box.Y+(int)(box.Height*(mask=="reference"?.33:.87)));
                if(mask=="model margin"||mask=="outside crop")hide(box.Left-(mask=="model margin"?3:12),box.Y+40);
                if(mask=="one rim row"||mask=="six rim rows")
                    for(int y=0;y<(mask=="one rim row"?1:6);y++)for(int x=box.Left;x<box.Right;x++)hide(x,box.Top+y);
                bool face=mask!="six rim rows"&&mask!="reference",speech=mask!="mouth edge"&&mask!="reference";
                Check(EyeRoom.Within(frame,box)&&EyeRoom.FaceWithin(frame,box)==face&&EyeRoom.From(frame).Supports(box,true)==face&&
                    EyeRoom.SpeechWithin(frame,box)==speech&&EyeRoom.IdentityWithin(frame,box)==(mask=="clear"||mask=="outside crop"),
                    "Son göz konumunda yüz ve ağız ölçümleri kendi görünür pikselleriyle doğrulanıyor · "+mask+" / "+yaw);
            }
        }
        static MeshFrame EyeBlock(DateTime at,double radius,int group){
            var part=new MeshPart{Kind=group,Indices=new[]{0,1,2,0,2,3},Colours=new[]{0x106038,0x95d62f,0x16502a,0x90a048},
                Points=new[]{new Point3D(-radius,-radius,.5),new Point3D(radius,-radius,.5),
                    new Point3D(radius,radius,.5),new Point3D(-radius,radius,.5)}};
            var mesh=new MeshFrame(at);mesh.Parts.Add(part);return mesh;
        }
        static void EyeRecognitionChecks(string dir){
            FaceTimingChecks();
            RectifiedMotionClock();
            PeerContinuityChecks(Path.Combine(dir,"gorsel-bellek"));
            var now=DateTime.UtcNow;
            var detector=WinTask.Run(FaceDetector.CreateAsync()).GetAwaiter().GetResult();
            using(var observer=new CameraSense{ProfilesAllowed=true})
            using(var model=new FaceModel())
            using(var portrait=PortraitAt(new Rectangle(175,50,225,255)))
            using(var image=RoomVision.Copy(portrait))
            using(var gray=SoftwareBitmap.Convert(portrait,BitmapPixelFormat.Gray8)){
                var direct=WinTask.Run(detector.DetectFacesAsync(gray)).GetAwaiter().GetResult();
                float[] edges;var original=model.Feature(portrait,direct.Single().FaceBox,out edges);
                var field=new Retina().Read(image,RetinalAim.Centre,now,5);field.CameraTime=TimeSpan.FromSeconds(13);
                Func<double,MeshFrame,SpatialFrame> see=(yaw,block)=>new SpatialRetina(EyeSample(yaw),now).Observe(field,block,null,null);
                var forward=see(0,null);var one=EyeRoom.From(forward);
                var view=observer.Detect(one,detector,true,true,0).GetAwaiter().GetResult();
                Check(view.Count==1&&view.Suitable&&view.Vector!=null&&FaceModel.Similarity(original,view.Vector)>.70&&
                    one.Field.Acquired==5&&one.Field.CameraTime==field.CameraTime,"Göz girdisi yüzü tanınabilir tutar ve ses eşleşmesi özgün alım zamanını taşır");
                var masked=see(0,null);var box=view.Box;
                var crop=new FaceCrop(box.X,box.Y,box.Width,box.Height,masked.RoomWidth,masked.RoomHeight);
                int px=crop.X(1),py=crop.Y(FaceCrop.Size/2);
                double dx=(.5*masked.RoomWidth-px-.5)*1.82/masked.RoomWidth;
                double dy=(.5*masked.RoomHeight-py-.5)*1.82/masked.RoomWidth;
                int u=(int)(SpatialFrame.W*.5+SpatialRetina.Focal*dx*masked.Eyes.Right.X);
                int v=(int)(SpatialFrame.H*.5-SpatialRetina.Focal*dy*masked.Eyes.Up.Y);
                masked.Source[v*SpatialFrame.W+u]=3;masked.Pixels[7]--;masked.Pixels[3]++;
                var partial=observer.Detect(EyeRoom.From(masked),detector,true,true,0).GetAwaiter().GetResult();
                Check(px<box.Left&&partial.Count==1&&EyeRoom.FaceWithin(masked,partial.Box)&&!partial.Suitable&&
                    partial.Vector==null&&partial.Edges==null,
                    "Portre görünürken tanıma ağının çevreden aldığı örnek örtülürse kimlik ve görsel bellek izi üretilmez");
                var angled=see(36,null);var tilted=observer.Detect(EyeRoom.From(angled),detector,true,false,0).GetAwaiter().GetResult();
                Check(tilted.Count==1&&FaceModel.Similarity(original,tilted.Vector)>.70&&Math.Abs(tilted.Direction.X-view.Direction.X)<.08,
                    "Baş döndüğünde görünür yüzün yönü ve korumalı şablonla benzerlik korunur");
                var previousBox=new Rectangle(0,0,60,60);
                var moved=observer.Detect(one,detector,false,false,0,previousBox).GetAwaiter().GetResult();
                var turned=observer.Detect(EyeRoom.From(angled),detector,false,false,0,box).GetAwaiter().GetResult();
                Check(!box.IntersectsWith(previousBox)&&moved.Matched&&moved.Vector!=null&&
                    turned.Suitable&&!turned.Matched&&turned.Vector==null,
                    "Örtüşmeyen yüz sıradaki karşılaştırmayı beklemez, baş dönüşü tek başına yeni kimlik oyu üretmez");
                observer.ProfilesAllowed=false;
                var hidden=observer.Detect(one,detector,false,false,0,previousBox).GetAwaiter().GetResult();
                Check(!hidden.Matched&&hidden.Vector==null&&hidden.Edges==null,
                    "Görüntüdeki yer değişimi yüz hatırlama iznini aşamaz");
                var anonymous=observer.Detect(one,detector,true,false,0).GetAwaiter().GetResult();
                Check(anonymous.Count==1&&anonymous.Vector==null&&anonymous.Edges==null&&Double.IsNaN(anonymous.Contrast),
                    "Yüz hafızası izni yokken kişi şablonu ve ağız izi oluşturulmaz");
                var blind=see(180,null);var side=see(90,null);var cover=see(0,EyeBlock(now,.17,2));
                Check(EyeRoom.From(blind)==null&&EyeRoom.From(new SpatialRetina(EyeSample(0,0,1),now).Observe(field,null,null,null))==null&&
                    !EyeRoom.Within(side,view.Box)&&!EyeRoom.Within(cover,view.Box),"Arkadaki veya örtülen yüz güncel görme kanıtı sunamaz");
                var blocked=EyeRoom.From(cover);var unseen=observer.Detect(blocked,detector,false,false,0).GetAwaiter().GetResult();
                var visibleGroup=blocked.VisibleGroup(new BirdDetector.Proposal{Bounds=new Rectangle(56,65,38,30),
                    Multiple=true,Partner=view.Box});
                Check(unseen.Count==0&&!blocked.Supports(view.Box,true)&&(visibleGroup==null||!visibleGroup.Multiple),
                    "Dal yüzü örterse tanıma ve görünmeyen ikinci nesneye ilişkin karşılaştırma durur");
                Check(CameraSense.Independent(forward,now.AddMilliseconds(-220),now)&&!CameraSense.Independent(angled,now,now)&&
                    !CameraSense.Independent(forward,now.AddSeconds(-1),now.AddSeconds(2)),"Aynı kameranın yeni açıdaki çizimi ve geç sonuçlar bağımsız oya dönüşmez");
                var before=one.Field.Colour.ToArray();Array.Clear(field.Colour,0,field.Colour.Length);
                Check(EyeRoom.From(forward).Field.Colour.SequenceEqual(before),"Tanıma yolu göz ağına giren kare dışında hiçbir kamera pikselini okuyamaz");
                var a=new BirdDetector.Proposal{Bounds=new Rectangle(111,44,130,180),Class=19};
                var b=new BirdDetector.Proposal{Bounds=new Rectangle(110,46,129,170),Class=11};
                Check(RoomItem.EyeProposals(new[]{a,b},one).Length==0,"Aynı alana çelişen iki sınıf verilirse ikisi de bellek dışında kalır");
            }
            EyePeerChecks(now);
            CoverMemoryChecks(Path.Combine(dir,"nesne-surekliligi"));
            EyeFormChecks(dir,now);
        }
        static void EyePeerChecks(DateTime at){
            var frame=EyeBlock(at,.1,1);var pose=EyeSample(0);
            var tracker=new EyeFlock();
            Func<int,int,int,bool,SpatialFrame> take=(ms,stamp,turn,cover)=>{
                var point=at.AddMilliseconds(ms);var peerAt=at.AddMilliseconds(stamp);
                var remote=new MeshFrame(peerAt);remote.Parts.Add(frame.Parts[0]);
                string session=ms<400?new string('a',32):new string('b',32);
                var wire=SceneWire.Decode(SceneWire.Encode(remote,pose,session),session,point);
                var photo=new RetinalField(120,90,RetinalAim.Centre,point);
                var f=new SpatialRetina(EyeSample(turn),point).Observe(photo,cover?EyeBlock(point,.15,3):null,wire,null);
                f.Body=new Rectangle(-290,19,120,135);f.Evidence=EyeEvidence.Read(f);return f;
            };
            var first=take(0,0,0,false);tracker.Observe(first);
            Check(first.Evidence.Birds.Count==1&&tracker.Visible.Length==0,"Görünür 3B tüyler adaydır, tek kare bir kuşu tanıtmıyor");
            tracker.Observe(take(300,0,0,false));
            Check(tracker.Visible.Length==0,"Aynı 3B yüzey yeniden çizildiğinde ikinci kuş gözlemi oluşmaz");
            var next=take(600,600,0,false);tracker.Observe(next);
            Check(tracker.Visible.Length==1&&tracker.Visible[0].Hits==2&&tracker.Visible[0].Sight.Bounds==first.Body&&
                tracker.Visible[0].Sight.Colors.SequenceEqual(first.Evidence.Birds.Single().Colors)&&tracker.Visible[0].Samples==1,
                "Başka bir oturum kimliği aynı görünür renk ve duruşun izlenmesini değiştirmez, masaüstü konumu korunur");
            Check(tracker.Take(next.At)&&!tracker.Take(next.At),"Tek görüş sosyal belleğe ikinci kez teslim edilemez");
            var blocked=take(800,800,0,true);tracker.Observe(blocked);
            Check(blocked.Evidence.Birds.Count==0&&tracker.Visible.Length==0&&take(1000,1000,180,false).Evidence.Birds.Count==0,
                "Kuşun 3B paketi gelmeye devam etse de kap arkasında veya görüş dışında tüy kanıtı yoktur");
            var empty=take(1200,1200,0,false);
            for(int i=0;i<empty.Bgr.Length;i++)empty.Bgr[i]=120;
            Check(EyeEvidence.Read(empty).Birds.Count==0,"Tek renkli yüzeyde kuş etiketi tek başına tanıdıklık sağlamaz");
            var pair=new SpatialFrame(EyeSample(0),at){CropIndex=new byte[SpatialFrame.W*SpatialFrame.H]};
            for(int k=0;k<2;k++){
                pair.Regions.Add(new ParrotSight{Bounds=new Rectangle(k*210,20,110,140),CapturedUtc=at});
                for(int y=60;y<98;y++)for(int x=0;x<24;x++){
                    int i=SpatialFrame.W*y+40+k*120+x;
                    pair.Source[i]=14;pair.CropIndex[i]=(byte)(k+1);pair.Bgr[4*i+k]=(byte)(x*8+50);
                }
            }
            var both=EyeEvidence.Read(pair).Birds;
            Check(both.Count==2&&ParrotSight.Difference(both[0].Colors,both[1].Colors)>.9,"İki ayrı 2B kesitin tüy renkleri tek bir kimlikte karışmaz");
        }
        static void PeerFormCaptureContinuity(DateTime at){
            var memory=new FormMemory();
            var eyes=EyeSample(0);
            Action<double,double,char> receive=(seconds,capture,publisher)=>{
                var now=at.AddSeconds(seconds);string session=new string(publisher,32);
                var mesh=EyeBlock(at.AddSeconds(capture),.08,3);
                var wire=SceneWire.Decode(SceneWire.Encode(mesh,eyes,session),session,now);
                var room=new RetinalField(144,80,RetinalAim.Centre,now);
                var frame=new SpatialRetina(eyes,now).Observe(room,null,wire,null);
                frame.Evidence=EyeEvidence.Read(frame);
                if(!frame.Evidence.Forms.Single().External)throw new InvalidOperationException("Dış yüzey örneği bekleniyordu");
                memory.Observe(frame,seconds+1);
            };
            receive(0,0,'a');receive(.6,.6,'b');receive(1.2,.6,'b');
            Check(memory.Patterns.Count==0,"Yayın yeniden açılınca ilk 3B görünüm ve tekrar çizimi eski yayındaki tek ölçümü doğrulamaz");
            receive(1.8,1.8,'b');
            Check(memory.Patterns.Single().Pattern.Visits==1,"Yeni yayında iki bağımsız örnek tek görünüm izi oluşturur");
            receive(32,32,'c');receive(32.6,32.6,'c');receive(33.2,33.2,'c');
            Check(memory.Patterns.Single().Pattern.Visits==2&&memory.Familiar==1,
                "Öğrenilmiş görünüm yayıncı değişince de renk ve biçiminden yeniden tanınabilir");
        }
        static void ShortFormInterruption(DateTime at){
            int paths=0;
            foreach(bool external in new[]{false,true})foreach(string interruption in new[]{"hidden","other","restart","visible","late"}){
                if(!external&&interruption=="restart")continue;
                var forms=new FormMemory();
                Action<double,double,int,string> deliver=(arrival,capture,variant,stream)=>{
                    var stamp=at.AddSeconds(capture);
                    var f=new SpatialRetina(EyeSample(0),at.AddSeconds(arrival)).Observe(
                        new RetinalField(144,80,RetinalAim.Centre,stamp),EyeBlock(stamp,.08,3),null,null);
                    f.Evidence=EyeEvidence.Read(f);f.MeshAt=stamp;f.MeshSession=stream;
                    var sample=f.Evidence.Forms.Single();sample.External=external;
                    if(variant==1)f.Evidence.Forms.Clear();
                    if(variant==2){sample.Values=new double[18];sample.Values[9]=1;}
                    forms.Observe(f,arrival+100);
                };
                deliver(1,1,0,"a");deliver(1.13,1.13,0,"a");
                if(forms.Patterns.Count!=0)throw new Exception("Sık görünüm tek başına öğrenildi");
                deliver(interruption=="late"?.9:1.26,interruption=="late"?.9:1.26,
                    interruption=="hidden"||interruption=="late"?1:interruption=="other"?2:0,interruption=="restart"?"b":"a");
                deliver(1.52,1.52,0,"a");
                bool uninterrupted=interruption=="visible"||interruption=="late";
                if(forms.Patterns.Count!=(uninterrupted?1:0))
                    throw new Exception("İki ölçüm arasındaki görünürlük kesintisi yanlış işlendi · "+interruption);
                deliver(2.05,2.05,0,"a");
                if(forms.Patterns.Single().Pattern.Visits!=1)throw new Exception("Kesinti sonrasında biçim belleği toparlanmadı");
                paths++;
            }
            Check(paths==9,"Dokuz dizide ara görüntü kaybolmayı gösterebiliyor, tek başına yeni bir öğrenme örneği eklemiyor");
            foreach(bool external in new[]{false,true}){
                var forms=new FormMemory();
                Action<double,double> deliver=(arrival,capture)=>{
                    var stamp=at.AddSeconds(capture);
                    var f=new SpatialRetina(EyeSample(0),at.AddSeconds(arrival)).Observe(
                        new RetinalField(144,80,RetinalAim.Centre,stamp),EyeBlock(stamp,.08,3),null,null);
                    f.Evidence=EyeEvidence.Read(f);f.MeshAt=stamp;f.Evidence.Forms.Single().External=external;
                    forms.Observe(f,arrival+100);
                };
                deliver(1,1);deliver(2,2);deliver(28,27);deliver(29,28);deliver(31,28);
                bool familiar=forms.Familiar==1&&forms.Observed==1;
                deliver(32,28.999);bool expired=forms.Familiar==0&&forms.Observed==0;
                deliver(33,38);bool future=forms.Familiar==0&&forms.Observed==0;
                deliver(34,34);deliver(35,35);
                Check(familiar&&expired&&future&&forms.Familiar==1&&forms.Patterns.Single().Pattern.Visits==2,
                    "Üç saniyelik görünüm sınırda tanınıyor, eski ve ileri tarihli yüzey tanıma sayacını veya sonrasını bozmuyor · "+external);
            }
        }
        static void RetinalFormAgreement(DateTime at){
            int paths=0;
            foreach(bool external in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(int axis in new[]{10,12,15,17})
            foreach(string kind in new[]{"split","tie","edge","around","known","new"}){
                var forms=new FormMemory();int across=axis==17?10:axis+1;
                Func<double,double,double[]> code=(x,y)=>{
                    var values=new double[18];values[1]=1;values[axis]=x;values[across]=.35+y;return values;
                };
                forms.Patterns.Add(new LearnedForm{Pattern=new VisualUnit{Centre=code(.30,0),Visits=2},Last=12});
                if(kind=="split"||kind=="tie")
                    forms.Patterns.Add(new LearnedForm{Pattern=new VisualUnit{Centre=code(.54,0),Visits=2},Last=15});
                var first=code(.32,0);var second=code(.36,0);
                if(kind=="split"||kind=="tie"){first=code(.38,0);second=code(kind=="tie"?.42:.46,0);}
                if(kind=="edge"){first=code(.52,0);second=code(.59,0);}
                if(kind=="around"){first=code(.549,-.08);second=code(.549,.08);}
                if(kind=="new"){first=code(.82,0);second=code(.90,0);}
                int count=forms.Patterns.Count;
                for(int i=0;i<2;i++){
                    var time=at.AddSeconds(.6*i);
                    var frame=new SpatialFrame(EyeSample(0),time){CameraAt=time,MeshAt=time,MeshSession="aynı",Evidence=new EyeEvidence()};
                    frame.Evidence.Forms.Add(new EyeEvidence.Sample{Values=(i==0)!=reverse?first:second,External=external});
                    forms.Observe(frame,100+.6*i);
                }
                bool known=kind=="known",novel=kind=="new";
                if(forms.Observed!=1||!forms.Valid(101)||forms.Patterns.Count!=count+(novel?1:0)||
                    forms.Patterns[0].Pattern.Visits!=(known?3:2)||
                    forms.Patterns[0].Last!=(known?100.6:12)||
                    !Near(forms.Patterns[0].Pattern.Centre[axis],known?(.60+.34)/3:.30)||
                    count==2&&forms.Patterns[1].Pattern.Visits!=2||
                    novel&&(!Near(forms.Patterns[count].Pattern.Centre[axis],.86)||forms.Patterns[count].Pattern.Visits!=1))
                    throw new Exception("Retina görünümünün iki ölçümü: "+kind+" / "+axis+" / "+reverse);
                paths++;
            }
            Check(paths==96,"96 iki kareli retina görünümünde kararsız ölçümler eski izi güçlendirmiyor, tutarlı yeni ve tanıdık yüzeyler iki görünümün ortalamasıyla öğreniliyor");
            int pathsWithMiddle=0;
            foreach(bool external in new[]{false,true})foreach(bool redraw in new[]{false,true})
            foreach(double middle in new[]{.38,.42,.46}){
                var forms=new FormMemory();
                Func<double,double[]> signal=d=>{var a=new double[18];a[0]=1;a[11]=d;return a;};
                foreach(double centre in new[]{.30,.54})forms.Patterns.Add(new LearnedForm{Last=1,
                    Pattern=new VisualUnit{Centre=signal(centre),Visits=2}});
                for(int i=0;i<4;i++){
                    double time=i==1&&!redraw?.2:i*.6;
                    var capture=at.AddSeconds(redraw&&i==1?0:time);
                    var f=new SpatialFrame(EyeSample(0),at.AddSeconds(time)){CameraAt=capture,MeshAt=capture,Evidence=new EyeEvidence()};
                    f.Evidence.Forms.Add(new EyeEvidence.Sample{External=external,Values=signal(i==1?middle:.38)});
                    forms.Observe(f,100+time);
                    int visits=i>=3||i==2&&middle==.38?3:2;
                    if(forms.Patterns.Count!=2||forms.Patterns[0].Pattern.Visits!=visits||forms.Patterns[1].Pattern.Visits!=2)
                        throw new Exception("Aradaki çelişkili retina görünümü eski örneği sonraki örneğe bağladı");
                }
                pathsWithMiddle++;
            }
            Check(pathsWithMiddle==12,"12 yeniden çizim ve ara çekimde çelişen görünüm örnek zincirini kesiyor, sonraki iki açık ölçüm öğrenilebiliyor");
        }
        static void SimultaneousSurfaces(DateTime at){
            int paths=0;
            foreach(bool external in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(bool swapFrames in new[]{false,true})foreach(bool replay in new[]{false,true})
            foreach(string kind in new[]{"closer","equal","identical"}){
                var forms=new FormMemory();
                double[] single={.30,.80};
                double[] pair=kind=="equal"?new[]{.23,.37,.80}:
                    kind=="identical"?new[]{.31,.31,.80}:new[]{.44,.31,.80};
                Action<double,double,double[]> deliver=(time,stamp,values)=>{
                    var capture=at.AddSeconds(stamp);
                    var f=new SpatialFrame(EyeSample(0),at.AddSeconds(time)){
                        CameraAt=capture,MeshAt=capture,MeshSession="a",Evidence=new EyeEvidence()};
                    foreach(double value in reverse?values.Reverse():values){
                        var feature=new double[18];feature[0]=1;feature[14]=value;
                        f.Evidence.Forms.Add(new EyeEvidence.Sample{External=external,Values=feature});
                    }
                    forms.Observe(f,100+time);
                };
                deliver(0,0,swapFrames?pair:single);
                if(replay)deliver(.2,0,swapFrames?pair:single);
                deliver(.6,.6,swapFrames?single:pair);
                var centres=forms.Patterns.Select(p=>p.Pattern.Centre[14]).OrderBy(x=>x).ToArray();
                if(forms.Observed!=(swapFrames?single:pair).Length||!forms.Valid(101)||
                    centres.Length!=(kind=="equal"?1:2)||!Near(centres.Last(),.80)||
                    centres.Length==2&&!Near(centres[0],.305)||forms.Patterns.Any(p=>p.Pattern.Visits!=1))
                    throw new Exception("Eşzamanlı yüzeylerde yakın görünüm karıştı · "+kind+" / "+swapFrames+" / "+reverse);
                paths++;
            }
            Check(paths==48,"48 çift çekimde yüzeylerin sırası sonucu değiştirmiyor, eşit adaylar belirsiz kalıyor ve ayrı görülen yüzey öğreniliyor");
        }
        static void SharedFormVisit(DateTime at){
            int paths=0;
            foreach(int axis in new[]{10,14,17})foreach(int visits in new[]{1,4})
            foreach(bool reverse in new[]{false,true})foreach(bool duplicate in new[]{false,true})
            foreach(bool replay in new[]{false,true}){
                Func<double,double[]> code=v=>{var a=new double[18];a[3]=1;a[axis]=v;return a;};
                var forms=new FormMemory();
                forms.Patterns.Add(new LearnedForm{Pattern=new VisualUnit{Centre=code(.40),Visits=visits},Last=12});
                forms.Patterns.Add(new LearnedForm{Pattern=new VisualUnit{Centre=code(.91),Visits=1},Last=10});
                for(int i=0;i<3;i++){
                    var time=at.AddSeconds(.6*i);
                    var f=new SpatialFrame(EyeSample(0),time){CameraAt=time,MeshAt=replay&&i==1?at:time,
                        MeshSession="a",Evidence=new EyeEvidence()};
                    double[] values={.32,.56,.92};
                    foreach(int k in reverse?new[]{2,1,0}:new[]{0,1,2})
                        f.Evidence.Forms.Add(new EyeEvidence.Sample{Values=code(values[k]),External=k!=0});
                    if(duplicate)f.Evidence.Forms.Add(new EyeEvidence.Sample{Values=code(.32),External=true});
                    forms.Observe(f,100+.6*i);
                    double input=replay?.32:.44;
                    double centre=i==0?.40:(.40*visits+input)/(visits+1);
                    int secondVisits=i==0||i==1&&replay?1:2;
                    int familiar=(i==2||visits>=2?2+(duplicate?1:0):0)+(i==2&&!replay?1:0);
                    if(forms.Patterns.Count!=2||forms.Observed!=(duplicate?4:3)||forms.Familiar!=familiar||
                        forms.Patterns[0].Pattern.Visits!=visits+(i==0?0:1)||
                        !Near(forms.Patterns[0].Pattern.Centre[axis],centre)||
                        forms.Patterns[1].Pattern.Visits!=secondVisits||!forms.Valid(103))
                        throw new Exception("Aynı karşılaşmada tanınma ve öğrenme karıştı · "+i+" / "+reverse+" / "+duplicate+" / "+replay);
                }
                paths++;
            }
            Check(paths==48,"48 ortak görünüm dizisinde her sınıfa tek karşılaşma yazılıyor, iki bağımsız yüzey birlikte öğreniliyor ve aynı kare kendini tanıdık gösteremiyor");
        }
        static void NovelFormVisit(DateTime at){
            int paths=0;
            foreach(bool external in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(bool duplicate in new[]{false,true})foreach(string kind in new[]{"close","separate","bridge"}){
                double middle=kind=="separate"?.53:.31;
                var forms=new FormMemory();
                for(int i=0;i<2;i++){
                    var time=at.AddSeconds(.6*i);
                    var f=new SpatialFrame(EyeSample(0),time){CameraAt=time,MeshAt=time,MeshSession="a",Evidence=new EyeEvidence()};
                    double[] values=kind=="bridge"?new[]{.12,middle,.50}:new[]{.12,middle};
                    foreach(double value in reverse?values.Reverse():values){
                        var a=new double[18];a[3]=1;a[11]=value;
                        f.Evidence.Forms.Add(new EyeEvidence.Sample{Values=a,External=external});
                        if(duplicate&&value==middle)f.Evidence.Forms.Add(new EyeEvidence.Sample{Values=a,External=!external});
                    }
                    var separate=new double[18];separate[2]=1;
                    f.Evidence.Forms.Add(new EyeEvidence.Sample{Values=separate});
                    forms.Observe(f,100+.6*i);
                }
                var learned=forms.Patterns.Where(p=>p.Pattern.Centre[3]==1).OrderBy(p=>p.Pattern.Centre[11]).ToList();
                int count=kind=="bridge"?0:kind=="close"?1:2;
                if(learned.Count!=count||forms.Patterns.Count!=count+1||forms.Familiar!=0||!forms.Valid(101)||
                    forms.Patterns.Any(p=>p.Pattern.Visits!=1)||
                    count==1&&!Near(learned[0].Pattern.Centre[11],.215)||
                    count==2&&(!Near(learned[0].Pattern.Centre[11],.12)||!Near(learned[1].Pattern.Centre[11],.53)))
                    throw new Exception("Birlikte görülen yeni örneklerin kümesi sıraya bağlı · "+kind+" / "+reverse);
                paths++;
            }
            Check(paths==24,"24 yeni görünüm dizisinde benzer örnekler ortak bir iz bırakıyor, çelişkili zincir bekliyor ve bağımsız yüzey öğreniliyor");
            foreach(bool known in new[]{false,true})foreach(bool reverse in new[]{false,true}){
                Func<double,double,double[]> code=(x,y)=>{var a=new double[18];a[2]=1;a[11]=x;a[12]=y;return a;};
                var forms=new FormMemory();var single=code(.5,.54);
                if(known)forms.Patterns.Add(new LearnedForm{Pattern=new VisualUnit{Centre=single,Visits=2},Last=12});
                for(int i=0;i<2;i++){
                    var time=at.AddSeconds(.6*i);
                    var f=new SpatialFrame(EyeSample(0),time){CameraAt=time,Evidence=new EyeEvidence()};
                    var values=known?new[]{code(.38,.30),code(.62,.30)}:new[]{code(.38,.30),code(.62,.30),single};
                    foreach(var a in reverse?values.Reverse():values)f.Evidence.Forms.Add(new EyeEvidence.Sample{Values=a});
                    forms.Observe(f,100+.6*i);
                }
                Check(forms.Patterns.Count==(known?1:0)&&(!known||forms.Patterns[0].Pattern.Visits==2),
                    "Yeni örneklerin ortalaması başka bir görünümle çakışınca görüntü sırası iz oluşturmuyor · "+known+" / "+reverse);
            }
        }
        static void FormCaptureTimes(DateTime at){
            int paths=0;
            Func<double,double[]> code=v=>{var a=new double[18];a[3]=1;a[14]=v;return a;};
            foreach(bool external in new[]{false,true})foreach(double firstLag in new[]{0.0,1.125})
            foreach(double repeatLag in new[]{0.0,1.125})foreach(double interval in new[]{24.875,25,25.125}){
                var forms=new FormMemory();
                Action<double,double> deliver=(capture,lag)=>{
                    var stamp=at.AddSeconds(capture);
                    var f=new SpatialFrame(EyeSample(0),stamp.AddSeconds(lag)){CameraAt=stamp,MeshAt=stamp,
                        MeshSession="a",Evidence=new EyeEvidence()};
                    f.Evidence.Forms.Add(new EyeEvidence.Sample{Values=code(.4),External=external});
                    forms.Observe(f,100+capture+lag);
                };
                deliver(0,firstLag);deliver(1,firstLag);
                deliver(interval,repeatLag);deliver(interval+1,repeatLag);
                var known=forms.Patterns.Single();
                bool independent=interval>=25;
                if(known.Pattern.Visits!=(independent?2:1)||!Near(known.Last,101+(independent?interval:0)))
                    throw new Exception("Biçim karşılaşmasının aralığı görüntünün teslim gecikmesine bağlı · "+external+"/"+interval+"/"+firstLag+"/"+repeatLag);
                paths++;
            }
            foreach(bool swap in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(double older in new[]{24.875,25,25.125}){
                var forms=new FormMemory();
                forms.Patterns.Add(new LearnedForm{Pattern=new VisualUnit{Centre=code(.40),Visits=1},Last=100});
                for(int i=0;i<2;i++){
                    double first=older+i-1,second=26+i-1;
                    var f=new SpatialFrame(EyeSample(0),at.AddSeconds(second+.25)){
                        CameraAt=at.AddSeconds(swap?second:first),MeshAt=at.AddSeconds(swap?first:second),MeshSession="a",Evidence=new EyeEvidence()};
                    var a=new EyeEvidence.Sample{Values=code(.31),External=swap};
                    var b=new EyeEvidence.Sample{Values=code(.51),External=!swap};
                    f.Evidence.Forms.Add(reverse?b:a);f.Evidence.Forms.Add(reverse?a:b);
                    forms.Observe(f,100+second+.25);
                }
                var known=forms.Patterns.Single();
                double centre=(.40+(older<25?.51:.41))/2;
                if(known.Pattern.Visits!=2||!Near(known.Pattern.Centre[14],centre)||!Near(known.Last,126))
                    throw new Exception("Ortak görünümde geciken yüzey yeni ölçümün zamanını ödünç aldı");
                paths++;
            }
            Check(paths==36,"36 zaman dizisinde biçim belleği kamera ve 3B yüzeyi kendi alım anlarına göre öğreniyor, eski yüzey yenisinin zamanından pay almıyor");
            foreach(bool swap in new[]{false,true})foreach(bool reverse in new[]{false,true}){
                var forms=new FormMemory();
                for(int i=0;i<2;i++){
                    var early=at.AddSeconds(i+.25);var late=at.AddSeconds(i+1.25);
                    var f=new SpatialFrame(EyeSample(0),at.AddSeconds(i+2)){
                        CameraAt=swap?late:early,MeshAt=swap?early:late,MeshSession="a",Evidence=new EyeEvidence()};
                    var samples=new[]{new EyeEvidence.Sample{Values=code(.31),External=swap},
                        new EyeEvidence.Sample{Values=code(.47),External=!swap},new EyeEvidence.Sample{Values=code(.90),External=swap}};
                    foreach(var sample in reverse?samples.Reverse():samples)f.Evidence.Forms.Add(sample);
                    forms.Observe(f,102+i);
                }
                var records=forms.Patterns.OrderBy(p=>p.Pattern.Centre[14]).ToArray();
                if(records.Length!=2||!Near(records[0].Pattern.Centre[14],.39)||!Near(records[0].Last,102.25)||
                    !Near(records[1].Last,101.25))throw new Exception("Birlikte beliren iki yeni biçim aynı zamanla kaydedildi");
            }
            Check(true,"Dört yeni sahnede her biçim yalnız onu doğrulayan en son yüzeyin alım zamanıyla kaydediliyor");
        }
        static void FormCaptureContinuity(DateTime at){
            int paths=0;
            foreach(bool external in new[]{false,true})foreach(double firstLag in new[]{.25,1.25,2.375})
            foreach(double repeatLag in new[]{.25,1.25,2.5})foreach(double gap in new[]{0.0,1.25,2.875,3,3.015625}){
                double between=gap+repeatLag-firstLag;
                if(between<.5)continue;
                var forms=new FormMemory();var code=new double[18];code[4]=1;
                Action<double,double> deliver=(capture,lag)=>{
                    var stamp=at.AddSeconds(capture);
                    var f=new SpatialFrame(EyeSample(0),stamp.AddSeconds(lag)){
                        CameraAt=stamp,MeshAt=stamp,MeshSession="a",Evidence=new EyeEvidence()};
                    f.Evidence.Forms.Add(new EyeEvidence.Sample{Values=code,External=external});
                    forms.Observe(f,100+capture+lag);
                };
                deliver(0,firstLag);deliver(gap,repeatLag);
                bool eligible=gap>0&&gap<=3&&between<=3;
                if(forms.Patterns.Count!=(eligible?1:0)||eligible&&!Near(forms.Patterns[0].Last,100+gap))
                    throw new Exception("Art arda iki görüntünün alım aralığı teslim aralığına karıştı · "+firstLag+"/"+repeatLag+"/"+gap);
                paths++;
            }
            Check(paths==72,"72 dizide biçim doğrulaması için alım ve ekranda görülme aralıkları ayrı ayrı üç saniye içinde kalıyor");
            foreach(bool external in new[]{false,true}){
                var forms=new FormMemory();var code=new double[18];code[4]=1;
                for(int i=0;i<3;i++){
                    var arrival=at.AddSeconds(2+i);var stamp=i==0?at:arrival.AddSeconds(-.125);
                    var f=new SpatialFrame(EyeSample(0),arrival){CameraAt=stamp,MeshAt=stamp,MeshSession="a",Evidence=new EyeEvidence()};
                    f.Evidence.Forms.Add(new EyeEvidence.Sample{Values=code,External=external});
                    forms.Observe(f,.5+i);
                    if(forms.Observed!=(i==0?0:1)||forms.Patterns.Count!=(i==2?1:0))
                        throw new Exception("Yaşam saatinden önce alınan görüntü yeni biçim öğrenmeye katıldı");
                }
            }
            Check(true,"Kamera veya 3B kaynağından yaşam başlangıcını önceleyen görüntü gelince iz ancak iki yeni ölçümle kuruluyor");
        }
        // Render time and acquisition time can diverge independently for
        // the local view and a neighbour mesh. Exercise both clock orders.
        static void FormInterleavedCaptures(DateTime at){
            int paths=0;
            foreach(bool external in new[]{false,true})
            foreach(int ageMs in new[]{1,40,120,240})
            foreach(int cadenceMs in new[]{50,75,125}){
                var memory=new FormMemory();
                Action<int,int> show=(delivery,capture)=>{
                    var t=at.AddMilliseconds(delivery);
                    var sample=at.AddMilliseconds(capture);
                    var f=new SpatialFrame(EyeSample(0),t){CameraAt=external?t:sample,
                        MeshAt=external?sample:t,MeshSession="example",Evidence=new EyeEvidence()};
                    foreach(bool mesh in new[]{false,true}){
                        var code=new double[18];code[mesh?2:6]=1;
                        f.Evidence.Forms.Add(new EyeEvidence.Sample{Values=code,External=mesh});
                    }
                    memory.Observe(f,100+.001*delivery);
                };
                show(0,0);
                for(int ms=cadenceMs;ms<300;ms+=cadenceMs)show(ms,ms);
                show(360,360);
                show(500,360-ageMs);
                // Only the stream which supplied fresh evidence can learn.
                if(memory.Patterns.Count!=1||memory.Observed!=1||
                    memory.Patterns[0].Pattern.Centre[external?6:2]!=1)
                    throw new Exception("Ara ölçümden eski görüntü bir biçimi doğruladı");
                show(1000,1000);
                if(memory.Patterns.Count!=1)throw new Exception("Geç gelen kare yeni bir çift başlattı");
                show(1500,1500);
                if(memory.Patterns.Count!=2||memory.Patterns.Any(p=>p.Pattern.Visits!=1)||
                    !Near(memory.Patterns.Single(p=>p.Pattern.Centre[external?2:6]==1).Last,101.5))
                    throw new Exception("İki yeni ölçümle toparlanma başarısız");
                paths++;
            }
            Check(paths==24,"24 akışta geç gelen ölçüm biçim öğrenemiyor, diğer kaynağın iki yeni örneği korunuyor");
        }

        static void FormVisibilityBetweenScores(DateTime at){
            int paths=0;
            foreach(bool external in new[]{false,true})
            foreach(int gapMs in new[]{50,125,300})
            foreach(string state in new[]{"visible","covered","closed","missing"}){
                var memory=new FormMemory();
                var code=new double[18];code[3]=1;
                memory.Patterns.Add(new LearnedForm{Last=1,Pattern=new VisualUnit{Centre=code,Visits=2}});
                Action<int,int,string> show=(delivery,capture,kind)=>{
                    var t=at.AddMilliseconds(delivery);
                    var stamp=at.AddMilliseconds(capture);
                    var f=new SpatialFrame(EyeSample(0,0,kind=="closed"?1:0),t){
                        CameraAt=stamp,MeshAt=stamp,MeshSession="example",Evidence=new EyeEvidence()};
                    if(kind=="missing")f.Evidence=null;
                    else if(kind!="covered")f.Evidence.Forms.Add(new EyeEvidence.Sample{Values=code,External=external});
                    memory.Observe(f,100+.001*delivery);
                };
                show(0,0,"visible");
                show(gapMs,gapMs,state);
                var p=memory.Patterns[0];bool clear=state=="visible";
                if(memory.Observed!=(clear?1:0)||memory.Familiar!=memory.Observed||p.Pattern.Visits!=2)
                    throw new Exception("Kaybolan biçim yeni görüntüde hâlâ görünür sayıldı");
                show(500,gapMs,"visible");
                if(p.Pattern.Visits!=(clear?3:2)||memory.Familiar!=1)
                    throw new Exception("Görünür bir ara çekim kayboldu veya örtülü bir örnek öğrenildi");
                show(1000,1000,"visible");
                if(p.Pattern.Visits!=(clear?3:2))throw new Exception("Örtülen görüntü yeni bir ölçüm olarak yeniden kullanıldı");
                show(1500,1500,"visible");
                if(p.Pattern.Visits!=3||!Near(p.Last,clear?100+.001*gapMs:101.5))
                    throw new Exception("Yeniden görülen biçimin zamanı yanlış");
                paths++;
            }
            Check(paths==24,"24 dizide örtü, kapanan göz ve eksik veri hemen ayrılıyor, aynı görüntü yeni iz eklemiyor");
        }

        static void FormLightStability(DateTime at){
            int paths=0;
            foreach(bool remote in new[]{false,true}){
                Func<double,double,int,SpatialFrame> view=(seconds,closure,rgb)=>{
                    var t=at.AddSeconds(seconds);var eye=EyeSample(0,0,closure);
                    var block=EyeBlock(t,.08,3);
                    for(int i=0;i<4;i++)block.Parts[0].Colours[i]=rgb;
                    string session=new string('a',32);
                    var mesh=remote?SceneWire.Decode(SceneWire.Encode(block,eye,session),session,t):null;
                    var frame=new SpatialRetina(eye,t).Observe(new RetinalField(144,80,RetinalAim.Centre,t),
                        remote?null:block,mesh,null);
                    var original=(byte[])frame.Bgr.Clone();
                    frame.Evidence=EyeEvidence.Read(frame);
                    if(!original.SequenceEqual(frame.Bgr))throw new Exception("Biçim belleği retina girdisini değiştirdi");
                    return frame;
                };
                foreach(int colour in new[]{0x3f3f3f,0x404040,0x7f7f7f,0x808080,0xbfbfbf,0xc0c0c0,0x939393,0xc8c8c8,0xff8822,0x369448,0x374bc6,0x9d8080})
                foreach(double closure in new[]{.12,.32,.40,.50,.55}){
                    var open=view(0,0,colour);var dim=view(.5,closure,colour);
                    var before=open.Evidence.Forms.Single();var after=dim.Evidence.Forms.Single();
                    if(before.External!=remote||after.External!=remote||
                        VisualUnit.Distance(before.Values,after.Values)>1e-10||
                        dim.Bgr.SequenceEqual(open.Bgr))throw new Exception("Göz kapağı sabit yüzeyin rengini değiştirdi");
                    var memory=new FormMemory();
                    memory.Observe(open,10);memory.Observe(dim,10.5);
                    memory.Observe(view(26,closure,colour),36);memory.Observe(view(26.5,0,colour),36.5);
                    memory.Observe(view(27,closure,colour),37);
                    if(memory.Patterns.Count!=1||memory.Patterns[0].Pattern.Visits!=2||memory.Familiar!=1||
                        !memory.Valid(37))throw new Exception("Kısık gözde aynı yüzey ayrı bir iz oluşturdu");
                    paths++;
                }
                var bright=view(0,.5,0xc8c8c8);var dark=view(1,0,0x646464);
                var a=bright.Evidence.Forms.Single().Values;var b=dark.Evidence.Forms.Single().Values;
                if(VisualUnit.Distance(a,b)<1||view(2,.551,0xc8c8c8).Evidence.Forms.Count!=0)
                    throw new Exception("Gerçek koyulaşma kayboldu veya kapalı göz biçim üretti");
            }
            Check(paths==120,"120 yerel ve paylaşılan yüzeyde göz kapağı etkisi renkten ayrılıyor, retina karanlık kalıyor");
        }

        static void FormPartialCover(DateTime at){
            int paths=0;
            foreach(bool remote in new[]{false,true})foreach(bool reverse in new[]{false,true})
            foreach(bool known in new[]{false,true})foreach(double drift in new[]{0.0,.02})
            foreach(string gap in new[]{"clear","first","between","changed"}){
                var memory=new FormMemory();
                Func<int,double,double[]> code=(bin,d)=>{
                    var c=new double[18];c[bin]=1;c[13]=.4+d;return c;
                };
                if(known)memory.Patterns.Add(new LearnedForm{Last=1,Pattern=new VisualUnit{Centre=code(2,0),Visits=2}});
                Action<int,int,int,double> show=(render,capture,bin,d)=>{
                    var t=at.AddMilliseconds(capture);
                    var f=new SpatialFrame(EyeSample(0),at.AddMilliseconds(render)){
                        CameraAt=t,MeshAt=t,MeshSession="example",Evidence=new EyeEvidence()};
                    foreach(int part in reverse?new[]{bin,6}:new[]{6,bin})if(part!=0)
                        f.Evidence.Forms.Add(new EyeEvidence.Sample{Values=code(part,d),External=remote});
                    memory.Observe(f,100+.001*render);
                };
                show(0,0,2,0);
                show(125,125,gap=="first"?0:2,0);
                show(250,125,gap=="between"?0:gap=="changed"?3:2,drift);
                show(375,125,2,0);
                show(500,125,2,drift);
                bool clear=gap=="clear";
                Func<int> visits=()=>memory.Patterns.Where(p=>p.Pattern.Centre[2]==1).Sum(p=>p.Pattern.Visits);
                int initial=known?2:0;
                if(memory.Observed!=2||memory.Familiar!=(known?1:0)||visits()!=initial+(clear?1:0)||
                    !Near(memory.Patterns.Single(p=>p.Pattern.Centre[6]==1).Last,100.125))
                    throw new Exception("Yandaki yüzeyin sürekliliği örtülen biçime aktarıldı");
                show(1000,1000,2,0);
                if(visits()!=initial+(clear?1:0))throw new Exception("Yeniden çizilen eksik ölçüm yeni bir çift başlattı");
                show(1500,1500,2,0);
                if(memory.Patterns.Count!=2||visits()!=initial+1||
                    !Near(memory.Patterns.Single(p=>p.Pattern.Centre[2]==1).Last,clear?100.125:101.5))
                    throw new Exception("Örtülen yüzey yeni bir çiftle toparlanamadı");
                paths++;
            }
            Check(paths==64,"64 çoklu görünümde örtülen biçim iki yeni ölçüm bekliyor, açık kalan yüzey kendi ölçümünü koruyor");
        }

        static void EyeFormChecks(string dir,DateTime at){
            GradedFormChecks(at,dir);
            GradedFormStudy(at,886513,1024);
            GradedFormStudy(at,399123,4096);
            FormOffsetChecks(at);
            FormSpreadChecks(at,dir);
            FormContrastChecks(at,dir);
            FormOutlineChecks(at,dir);
            FormGapChecks(at);
            FormLightStability(at);
            FormPartialCover(at);
            FormInterleavedCaptures(at);
            FormVisibilityBetweenScores(at);
            FormCaptureTimes(at);
            FormCaptureContinuity(at);
            NovelFormVisit(at);
            SharedFormVisit(at);
            SimultaneousSurfaces(at);
            RetinalFormAgreement(at);
            ShortFormInterruption(at);
            PeerFormCaptureContinuity(at);
            var bird=Fresh();bird.Time=90;
            var initial=bird.Seed;var act=bird.Action;var intention=bird.Mind.Intention;
            var memory=bird.Mind.Vision.Forms;
            Func<double,double,int,SpatialFrame> shot=(seconds,stamp,part)=>{
                var now=at.AddSeconds(seconds);
                var cam=new RetinalField(144,80,RetinalAim.Centre,at.AddSeconds(stamp));
                var f=new SpatialRetina(EyeSample(0),now).Observe(cam,EyeBlock(now,.08,part),null,null);
                f.Evidence=EyeEvidence.Read(f);return f;
            };
            // Same measured colour and contour in two different streams.
            // Each must establish a stable view before contributing to a common prototype.
            var crossed=new FormMemory();
            var room=shot(0,0,3);var mesh=shot(.6,.6,3);
            mesh.Evidence.Forms.Single().External=true;mesh.MeshAt=mesh.At;
            crossed.Observe(room,1);crossed.Observe(mesh,1.6);
            Check(crossed.Patterns.Count==0,"Oda ve komşu yüzeyinin birer örneği birbirini doğrulamıyor");
            var blocked=shot(1.2,1.2,3);blocked.Evidence.Forms.Clear();blocked.MeshAt=blocked.At;
            crossed.Observe(blocked,2.2);
            var reveal=shot(1.8,1.8,3);reveal.Evidence.Forms.Single().External=true;reveal.MeshAt=reveal.At;
            crossed.Observe(reveal,2.8);
            Check(crossed.Patterns.Count==0,"Arada kaybolan yüzey ilk dönüş karesinde öğrenilmiş sayılmıyor");
            var held=shot(2.4,1.8,3);held.Evidence.Forms.Single().External=true;held.MeshAt=reveal.MeshAt;
            crossed.Observe(held,3.4);
            var second=shot(3,3,3);second.Evidence.Forms.Single().External=true;second.MeshAt=second.At;
            crossed.Observe(second,4);
            Check(crossed.Patterns.Count==1&&crossed.Patterns[0].Pattern.Visits==1,
                "Aynı kaynaktan iki ayrı örnek görünümü doğruluyor, aradaki yeniden çizim kanıtı çoğaltmıyor");
            memory.Observe(shot(0,0,3),1);memory.Observe(shot(.55,0,3),1.55);
            Check(memory.Patterns.Count==0,"Tek oda örneğinin tekrarıyla 3B görünüm öğrenilmez");
            for(int i=1;i<16;i++)memory.Observe(shot(i,i,3),i+1);
            Check(memory.Patterns.Single().Pattern.Visits==1&&memory.Familiar==0,"Sık görülen aynı yüzey tek karşılaşmada tanıdık olmaz");
            memory.Break();memory.Observe(shot(31,31,6),32);memory.Observe(shot(32,32,6),33);memory.Observe(shot(33,33,6),34);
            Check(memory.Familiar==1&&memory.Patterns.Single().Pattern.Visits==2&&bird.Seed==initial&&bird.Action==act&&bird.Mind.Intention==intention,
                "Farklı yüzey numarasında aynı renk ve biçim yeniden belirir, zihin ve hareket seçimi değişmez");
            var store=new Store(dir);store.Save(bird);
            var restored=Store.Read(store.FileName);var xml=File.ReadAllText(store.FileName);
            Check(restored.Mind.Vision.Forms.Patterns.Single().Pattern.Visits==2&&restored.Mind.Vision.Forms.Familiar==0&&
                !xml.Contains("SpatialFrame")&&!xml.Contains("EyeRoom")&&!xml.Contains("CropIndex")&&!xml.Contains("Bgr"),
                "Görsel ağırlıklar yeniden okunur, göz görüntüsü ve anlık tanıma sonucu kaydedilmez");
            memory.Patterns[0].Pattern.Centre[0]=Double.NaN;
            Check(!memory.Valid(100),"Geçersiz görsel ağırlık kayıt denetiminden geçemez");
        }
    }
}
