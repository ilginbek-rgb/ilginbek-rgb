using System;
using System.Linq;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static SpatialFrame SupportView(double t,byte tag,float depth,double yaw=0,double? meshTime=null,string session="peer",double closure=0){
            var eyes=EyeSample(yaw,0,closure);eyes.PixelsPerUnit=65;
            var at=CameraEpoch.AddSeconds(t);
            var frame=new SpatialFrame(eyes,at){CameraAt=at,HasMesh=meshTime.HasValue,MeshSession=meshTime.HasValue?session:null,
                MeshAt=meshTime.HasValue?CameraEpoch.AddSeconds(meshTime.Value):DateTime.MinValue};
            for(int y=75;y<105;y++)for(int x=134;x<186;x++){
                int k=y*SpatialFrame.W+x;frame.Source[k]=tag;frame.Distance[k]=depth;
                frame.Bgr[k*4+1]=100;
            }
            return frame;
        }
        static void SupportBlinkEvidence(DateTime at){
            // The colour-distance threshold is 51/255. At 46% transmission,
            // red 162 rounds to 75. Dividing 75 by .46 puts it above 163.
            var palm=new FootPose{X=-.105,Grip=1,Load=1}.Palm;
            foreach(int red in new[]{162,164})foreach(bool blinkFirst in new[]{false,true}){
                var memory=new ObjectContinuity();var trace=new SupportRecall();
                Action<double,int,bool,double> see=(time,r,covered,closed)=>trace.Observe(
                    GripSurfaceView(at.AddSeconds(time),palm,(r<<16)|0x6432,covered,closed),memory);
                see(0,112,false,0);see(.25,112,false,0);see(.5,112,true,0);
                see(1.1,red,false,blinkFirst?.54:0);
                if(!trace.Recalling||memory.Supports.Count!=0)throw new Exception("İlk bakış doğrulama için yeterli sayıldı");
                see(1.4,red,false,blinkFirst?0:.54);
                Check(!trace.Recalling&&memory.Supports.Count==1&&Near(memory.Supports.Single().Matches,red==162?1:0),
                    "Örtü kalkınca iki bakış renk eşiğinin aynı yanında kalıyor · "+red+" / "+blinkFirst);
            }
        }

        static void SupportRecallChecks(string dir){
            HandoverChecks();
            SupportBlinkEvidence(CameraEpoch);
            SupportContextChecks(dir);
            ThinSupportChecks();
            TexturedSupportChecks();
            SupportAcquisition();
            SupportCaptureOrder();
            InterruptedSupportClock();
            MovingSupportSource();
            SupportReturnTiming();
            MixedSupportReturn();
            ClosedSupportView();
            HollowBoughRecall();
            var furniture=new PerchFurniture();
            var modelBird=Fresh();var pose=new BirdMotion();pose.Sample(modelBird,0,false);furniture.Update(modelBird,pose);
            var reader=new SurfaceReader();var flat=new MeshFrame(CameraEpoch);
            foreach(var part in furniture.Root.Children.Where(furniture.IsContactShadow))
                reader.Add(flat,part,Matrix3D.Identity,2,false,null,furniture);
            Check(furniture.Root.Children.Count(furniture.IsContactShadow)==2&&flat.Parts.Count==0,
                "İki ayağın temas gölgesi 3B göz ağına veya paylaşılan modele katı yüzey olarak geçmiyor");
            reader.Add(flat,furniture.Root,Matrix3D.Identity,2,false,null,furniture);
            Check(flat.Parts.Any(p=>p.Kind==2)&&flat.Parts.Any(p=>p.Kind==4),"Gerçek dal ve suluk aynı duyu yolunda kalıyor");
            var memory=new ObjectContinuity();var trace=new SupportRecall();
            Action<SpatialFrame> feed=f=>trace.Observe(f,memory);
            foreach(bool change in new[]{false,true}){
                double start=change?10:0;
                feed(SupportView(start,2,2));feed(SupportView(start+.25,2,2));
                feed(SupportView(start+.5,1,1,change?0:150));
                Check(trace.Recalling,"Dalın izini bakış döndüğünde veya önüne bir cisim geldiğinde koruyor");
                for(int i=1;i<=8;i++)feed(SupportView(start+.5+i*.05,1,1,change?0:150));
                feed(SupportView(start+1.1,change?(byte)3:(byte)2,change?3:2));
                Check(memory.Supports.Count==(change?1:0),"İlk dönüş örneği beklentiyi tek başına güçlendirmiyor");
                feed(SupportView(start+1.4,change?(byte)3:(byte)2,change?3:2));
                Check(!trace.Recalling,"İki bağımsız dönüş ölçümünden sonra kısa süreli iz kapanıyor");
            }
            var e=memory.Supports.Single();
            Check(Near(e.Evidence,1.95)&&Near(e.Matches,.95)&&memory.ExpectSupport(.6)<.5,
                "Aynı destek beklentiyi güçlendiriyor, doğrulanmış değişim zayıflatıyor");
            feed(SupportView(12,2,2));feed(SupportView(12.3,2,2));feed(SupportView(12.6,1,1));
            Check(trace.Expectation(memory).HasValue&&Near(trace.Expectation(memory).Value,memory.ExpectSupport(.4)),
                "Öğrenilmiş beklenti ilk dönüş görüntüsünden önce okunabiliyor");
            feed(SupportView(13.2,2,2));feed(SupportView(13.5,3,3));feed(SupportView(13.8,3,3));
            Check(!trace.Recalling&&Near(e.Evidence,1.95),"Çelişkili iki açılma örneği sonraki karelerle birleştirilmiyor");
            foreach(string mode in new[]{"replay","unknown","withdraw","session","reset"}){
                feed(null);feed(SupportView(20,9,2,0,20));feed(SupportView(20.3,9,2,0,20.3));
                feed(SupportView(20.5,1,1,0,20.3));feed(SupportView(21,1,1,0,20.3));
                if(mode=="reset")feed(null);
                for(int i=0;i<5;i++){
                    double t=21.3+i*.3;
                    feed(SupportView(t,9,mode=="unknown"?0:2,0,mode=="withdraw"?(double?)null:mode=="replay"?20.3:t,
                        mode=="session"?"different":"peer"));
                }
                Check(Near(e.Evidence,1.95),"Eksik veya yinelenen bilgi yeni geri dönüş kanıtı sayılmıyor · "+mode);
            }
            var bird=Fresh();bird.Mind.Vision.Continuity=memory;
            var store=new Store(dir);store.Save(bird);var learned=Store.Read(store.FileName).Mind.Vision;
            Check(Near(learned.Continuity.ExpectSupport(.6),memory.ExpectSupport(.6))&&!learned.Support.Recalling,
                "Beklenti kayda geçerken konum ve geçici görüntü izi oturumda kalıyor");
        }
        static SpatialFrame GrainView(double t,int roll,bool diagonal,bool replaced){
            var rotation=Matrix3D.Identity;
            rotation.Rotate(new Quaternion(new Vector3D(0,0,1),roll));
            var eye=new EyePose(rotation.Transform(new Point3D(-.13,0,0)),rotation.Transform(new Point3D(.13,0,0)),
                rotation.Transform(new Vector3D(0,1,0)),0,t>=1?.37:0){PixelsPerUnit=65,Desktop=EyeSample(0).Desktop};
            var stamp=CameraEpoch.AddSeconds(t);
            var mesh=new MeshFrame(stamp);
            // A straight or oblique seam divides the five rays 4:1 or 3:2.
            double unit=2/SpatialRetina.Focal;
            Func<double,double,Point3D> p=(x,y)=>new Point3D(x*unit,y*unit,2);
            var lower=p(diagonal?4.5:0,-4);var upper=p(diagonal?-3.5:0,4);
            foreach(bool left in new[]{true,false}){
                int shade=replaced?0x158ED2:left?0x321D18:0xE2DAD6;
                double side=left?-12:12;
                mesh.Parts.Add(new MeshPart{Kind=2,Points=new[]{lower,upper,p(side,-4),p(side,4)},
                    Colours=Enumerable.Repeat(shade,4).ToArray(),Indices=new[]{0,1,2,2,1,3}});
            }
            return new SpatialRetina(eye,stamp).Observe(new RetinalField(32,18,RetinalAim.Centre,stamp),mesh,null,null);
        }
        static void TexturedSupportChecks(){
            int paths=0;
            foreach(bool diagonal in new[]{false,true})foreach(bool replaced in new[]{false,true})
            foreach(int roll in new[]{0,90,180,270}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();
                trace.Observe(GrainView(0,0,diagonal,false),memory);
                trace.Observe(GrainView(.25,0,diagonal,false),memory);
                trace.Observe(SupportView(.5,1,1),memory);
                if(!trace.Recalling)throw new Exception("Dal üzerindeki açık ve koyu çizgiler ilk izi sildi");
                trace.Observe(GrainView(1.1,roll,diagonal,replaced),memory);
                if(memory.Supports.Count!=0)throw new Exception("Tek görünümden dokulu dal öğrenildi");
                trace.Observe(GrainView(1.4,roll,diagonal,replaced),memory);
                if(memory.Supports.Count!=1||memory.Supports[0].Evidence!=1||memory.Supports[0].Matches!=(replaced?0:1))
                    throw new Exception("İzdüşümdeki dönüş ile dal değişimi karıştı · "+roll);
                paths++;
            }
            Check(paths==16,"16 izdüşümde gözün dönmesi ve kısılması iki tonlu dalın geri dönüşünden ve değişiminden ayrılıyor");

            paths=0;
            int k=(SpatialFrame.H/2-1)*SpatialFrame.W+SpatialFrame.W/2-1;
            var offsets=new[]{0,1,SpatialFrame.W,-1,-SpatialFrame.W};
            foreach(byte tag in new byte[]{2,9,SpatialRetina.NestBough})
            foreach(string mode in new[]{"mean","one outlier","shift","missing","single shade"}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();
                bool ambiguous=mode!="mean"&&mode!="one outlier";
                foreach(double t in new[]{0.0,.25,.5,1.1,1.4,1.7,2.0}){
                    var frame=t==.5?SupportView(t,1,1,0,t):SupportView(t,tag,2,0,t);
                    for(int n=0;n<offsets.Length&&t!=.5;n++){
                        int i=k+offsets[n];
                        int value=n<3?220:20;
                        if(t>=1.1&&t<=1.4){
                            if(mode=="mean"||mode=="one outlier"&&n==1)value=140;
                            if(mode=="single shade")value=220;
                            if(mode=="shift"&&n!=0)value=240-value;
                            if(mode=="missing"&&n>=3)frame.Distance[i]=0;
                        }
                        for(int c=0;c<3;c++)frame.Bgr[4*i+c]=(byte)value;
                    }
                    frame.HollowRevision=CameraEpoch;
                    trace.Observe(frame,memory);
                    if(t<(ambiguous?2:1.4)){
                        if(memory.Supports.Count!=0)throw new Exception("Belirsiz renk dağılımı kanıt sayıldı · "+mode);
                    }else break;
                }
                if(memory.Supports.Count!=1||memory.Supports[0].Evidence!=1||memory.Supports[0].Matches!=(mode=="mean"?0:1))
                    throw new Exception("Dalın beş renk ölçümü yanlış değerlendirildi · "+tag+" / "+mode);
                paths++;
            }
            Check(paths==15,"15 dizide tek örnek, renk ortalaması ve belirsiz doku üç dal kaynağında ayrı değerlendiriliyor");
        }
        static void SupportAcquisition(){
            int paths=0;
            foreach(bool external in new[]{false,true})foreach(bool established in new[]{false,true})
            foreach(bool recovered in new[]{false,true})foreach(string gap in new[]{"visible","blink","depth"}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();byte rail=external?(byte)9:(byte)2;
                Action<double,byte,float,double> see=(t,tag,depth,closure)=>
                    trace.Observe(SupportView(t,tag,depth,0,external?(double?)t:null,closure:closure),memory);
                see(10,rail,2,0);
                if(established)see(10.21,rail,2,0);
                see(10.30,rail,gap=="depth"?0:2,gap=="blink"?1:0);
                see(10.52,rail,2,0);
                if(recovered)see(10.73,rail,2,0);
                see(10.8,1,1,0);
                bool enough=established||recovered||gap=="visible";
                if(trace.Recalling!=enough)throw new Exception("Dal kısa görünümlerin arasında doğrulandı · "+gap);
                see(11.25,rail,2,0);see(11.50,rail,2,0);
                if(memory.Supports.Count!=(enough?1:0))throw new Exception("Yetersiz ilk gözlemden dönüş kanıtı oluştu");
                paths++;
            }
            Check(paths==24,"24 dizide göz kırpma ve eksik derinlik ilk görünümü kesiyor, daha önce doğrulanan dal kısa kesintiden sonra hatırlanabiliyor");
            foreach(double displayGap in new[]{.02,.199,.20,.25})foreach(double captureGap in new[]{0.0,.199,.20,.4}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();
                trace.Observe(SupportView(20,9,2,0,19),memory);
                trace.Observe(SupportView(20+displayGap,9,2,0,19+captureGap),memory);
                trace.Observe(SupportView(20.5,1,1,0,19+captureGap),memory);
                if(trace.Recalling!=(displayGap>=.20&&captureGap>=.20))
                    throw new Exception("Gecikmiş dal örnekleri görüşte geçirdikleri süreyi aştı · "+displayGap+" / "+captureGap);
            }
            int returns=0;
            foreach(bool changed in new[]{false,true})foreach(double displayGap in new[]{.02,.199,.20,.25})
            foreach(double captureGap in new[]{0.0,.199,.20,.4}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();
                trace.Observe(SupportView(10,2,2),memory);trace.Observe(SupportView(10.25,2,2),memory);
                trace.Observe(SupportView(10.5,1,1),memory);
                byte tag=changed?(byte)10:(byte)9;float depth=changed?3:2;
                trace.Observe(SupportView(12,tag,depth,0,11.5),memory);
                trace.Observe(SupportView(12+displayGap,tag,depth,0,11.5+captureGap),memory);
                if(memory.Supports.Count!=(displayGap>=.20&&captureGap>=.20?1:0))
                    throw new Exception("Dalın dönüşü çekim ve göz süreleri tamamlanmadan puanlandı");
                trace.Observe(SupportView(12.7,tag,depth,0,12.5),memory);
                if(memory.Supports.Count!=1||memory.Supports[0].Evidence!=1||memory.Supports[0].Matches!=(changed?0:1))
                    throw new Exception("Sonraki tutarlı dal görünümü bir kez öğrenilmedi");
                returns++;
            }
            Check(returns==32,"32 geri dönüşte önceki tahmin hem gözde hem kaynakta doğrulanınca bir kez puanlanıyor");
        }
        static SpatialFrame ThinSupport(double t,byte tag,int cx,int cy,int rx,int ry){
            var f=SupportView(t,tag,2,0,t);
            f.HollowRevision=CameraEpoch;
            for(int y=75;y<105;y++)for(int x=134;x<186;x++){
                if(Math.Abs(x-cx)<=rx&&Math.Abs(y-cy)<=ry)continue;
                int k=y*SpatialFrame.W+x;f.Source[k]=0;f.Distance[k]=0;
            }
            return f;
        }
        static void ThinSupportChecks(){
            int paths=0;
            foreach(byte tag in new byte[]{2,9,SpatialRetina.NestBough})
            foreach(int x in new[]{159,160,161})foreach(int y in new[]{89,90,91})
            foreach(int axis in new[]{0,1,2})foreach(bool replaced in new[]{false,true}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();
                foreach(double t in new[]{1.0,1.3,1.6,2.0,2.3}){
                    var frame=ThinSupport(t,t>=2&&replaced?(byte)3:tag,x,y,axis==1?10:1,axis==2?10:1);
                    if(t==1.6){
                        frame=SupportView(t,1,1,0,t);frame.HollowRevision=CameraEpoch;
                    }
                    trace.Observe(frame,memory);
                    if(t<2.3&&memory.Supports.Count!=0)throw new Exception("İnce dal tek görüntüden öğrenildi");
                }
                if(memory.Supports.Count!=1||memory.Supports[0].Evidence!=1||memory.Supports[0].Matches!=(replaced?0:1))
                    throw new Exception("İnce dalın doğrulanması örnekleme konumuna bağlı · "+tag+" / "+x+" / "+y+" / "+axis);
                paths++;
            }
            Check(paths==162,"162 dizide üç piksel genişliğindeki desteğin dönüşü ve değişmesi örnek ızgarasına bağlı değil");
            int rejected=0;
            foreach(int missing in new[]{0,-1,1,-SpatialFrame.W,SpatialFrame.W})
            foreach(float depth in new[]{0f,float.NaN,float.PositiveInfinity,4f}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();
                foreach(double t in new[]{1.0,1.3}){
                    var f=ThinSupport(t,2,160,90,1,1);
                    f.Distance[90*SpatialFrame.W+160+missing]=depth;
                    trace.Observe(f,memory);
                }
                trace.Observe(SupportView(1.6,1,1),memory);
                if(trace.Recalling)throw new Exception("Eksik veya kopuk beşli yamadan dal belleği oluştu");
                rejected++;
            }
            Check(rejected==20,"Geçersiz derinlik, kesinti ve tek başına görünen dal pikselleri ek görsel kanıt üretmiyor");
        }
        static void InterruptedSupportClock(){
            int paths=0;
            foreach(bool outside in new[]{false,true})foreach(bool changed in new[]{false,true})
            foreach(bool blink in new[]{false,true})foreach(double delay in new[]{.25,.35,.84,1,2.85,3}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();
                byte rail=outside?(byte)9:(byte)2,result=changed?(byte)(rail+1):rail;
                float depth=changed?3:2;
                Action<double,byte,float,double> put=(t,tag,z,closure)=>
                    trace.Observe(SupportView(t,tag,z,0,outside?(double?)t:null,closure:closure),memory);
                put(1,rail,2,0);put(1.3,rail,2,0);put(1.5,1,1,0);
                for(int i=1;i<delay;i++)put(1.5+i,1,1,0);
                double back=1.5+delay;
                put(back,result,depth,0);
                trace.Observe(SupportView(back+.05,result,blink?depth:0,0,outside?(double?)back:null,closure:blink?1:0),memory);
                if(outside)trace.Observe(SupportView(back+.10,result,depth,0,back),memory);
                put(back+.30,result,depth,0);
                if(memory.Supports.Count!=0)throw new Exception("Kesintiden sonraki tek gözlem kanıt sayıldı");
                put(back+.50,result,depth,0);
                if(memory.Supports.Count!=(delay>=.35?1:0)||memory.Supports.Any(e=>
                    e.Kind!=(delay<1?1:delay<3?2:3)||e.Matches!=(changed?0:1)||e.Evidence!=1))
                    throw new Exception("Doğrulama süresi örtülmeye eklendi · "+delay+" / "+outside+" / "+changed+" / "+blink);
                paths++;
            }
            Check(paths==48,"48 dal görünümünde göz kırpma ve eksik derinlik ilk dönüş saatini değiştirmiyor");
            foreach(bool cover in new[]{true,false}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();
                trace.Observe(SupportView(1,2,2),memory);trace.Observe(SupportView(1.3,2,2),memory);
                trace.Observe(SupportView(1.5,1,1),memory);trace.Observe(SupportView(2,2,2),memory);
                trace.Observe(SupportView(2.1,2,0),memory);
                trace.Observe(SupportView(2.2,cover?(byte)1:(byte)3,cover?1:3),memory);
                trace.Observe(SupportView(2.5,2,2),memory);trace.Observe(SupportView(2.8,2,2),memory);
                Check(memory.Supports.Count==0,"Yeni örtü veya çelişki önceki görünümle birleştirilmiyor · "+cover);
            }
        }
        static void SupportCaptureOrder(){
            int paths=0;
            foreach(bool outside in new[]{false,true})foreach(bool changed in new[]{false,true})
            foreach(bool delayed in new[]{false,true})foreach(bool local in new[]{false,true})
            foreach(bool cover in new[]{false,true}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();byte rail=outside?(byte)9:(byte)2;
                trace.Observe(SupportView(10,rail,2,0,9.95),memory);
                trace.Observe(SupportView(10.3,rail,2,0,10.25),memory);
                trace.Observe(SupportView(10.5,1,1,0,10.45),memory);
                byte result=changed?(byte)10:(byte)9;float depth=changed?3:2;
                trace.Observe(SupportView(11.5,result,depth,0,11.4),memory);
                byte opposed=cover?(local?(byte)1:(byte)8):changed?(local?(byte)2:(byte)9):(local?(byte)3:(byte)10);
                trace.Observe(SupportView(11.6,opposed,cover?1:changed?2:3,0,delayed?11.2:11.55),memory);
                trace.Observe(SupportView(11.82,result,depth,0,11.75),memory);
                bool measured=delayed&&!local;
                if(memory.Supports.Count!=(measured?1:0)||measured&&memory.Supports[0].Matches!=(changed?0:1))
                    throw new Exception("Gecikmiş 3B görünüm dal belleğini bozdu · "+outside+" / "+changed+" / "+delayed+" / "+local+" / "+cover);
                paths++;
            }
            Check(paths==32,"32 geri dönüşte önceki 3B ölçüm sonraki kanıtı silemiyor, güncel yerel engel ve çelişkiler hâlâ görülüyor");
            foreach(double oldSample in new[]{11.2,10.1,7.0})foreach(bool local in new[]{false,true}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();
                trace.Observe(SupportView(10,9,2,0,9.95),memory);
                trace.Observe(SupportView(10.3,9,2,0,10.25),memory);
                trace.Observe(SupportView(10.5,1,1,0,10.45),memory);
                trace.Observe(SupportView(11.5,9,2,0,11.4),memory);
                trace.Observe(SupportView(11.6,local?(byte)1:(byte)8,1,0,oldSample),memory);
                trace.Observe(SupportView(11.9,9,2,0,11.8),memory);
                if(memory.Supports.Count!=(local?0:1))throw new Exception("Eski örneğin yaşı örtülmenin sonucunu değiştirdi · "+oldSample+" / "+local);
            }
            foreach(bool changed in new[]{false,true})foreach(bool newSession in new[]{false,true}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();
                trace.Observe(SupportView(10,2,2),memory);trace.Observe(SupportView(10.3,2,2),memory);
                trace.Observe(SupportView(10.5,1,1,0,10.4),memory);
                trace.Observe(SupportView(11.5,1,1,0,11.4),memory);
                byte tag=changed?(byte)10:(byte)9;float depth=changed?3:2;
                string stream=newSession?"new":"peer";
                trace.Observe(SupportView(11.6,tag,depth,0,11.1,stream),memory);
                trace.Observe(SupportView(11.9,tag,depth,0,11.8,stream),memory);
                if(memory.Supports.Count!=(newSession?1:0))throw new Exception("İlk açılma örneği ayrı yayın saatinden ödünç alındı");
                trace.Observe(SupportView(12.2,tag,depth,0,12.1,stream),memory);
                if(memory.Supports.Count!=1||memory.Supports[0].Matches!=(changed?0:1)||memory.Supports[0].Evidence!=1)
                    throw new Exception("Bağımsız yeni ölçümler eski yayından sonra toparlanamadı");
            }
        }
        static void HollowBoughRecall(){
            var pose=EyeSample(0);var revision=CameraEpoch.AddSeconds(80);
            foreach(string mode in new[]{"bough","shell only","covered by shell","substitution","withdrawn","new geometry"}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();
                var wood=EyeBlock(revision,.28,mode=="shell only"?15:SpatialRetina.NestBough);
                var part=wood.Parts[0];
                part.Points=part.Points.Select(p=>pose.ToDesktop(p+new Vector3D(0,0,.4))).ToArray();
                var replacement=new MeshFrame(revision.AddSeconds(1));replacement.Parts.Add(part);
                bool remembered=false,groups=false;
                foreach(double t in new[]{100.0,100.3,100.6,101.2,101.5}){
                    var stamp=CameraEpoch.AddSeconds(t);
                    var geometry=t>=101.2&&mode=="withdrawn"?null:t>=101.2&&mode=="new geometry"?replacement:wood;
                    MeshFrame local=null;
                    if(t==100.6&&mode!="covered by shell")local=EyeBlock(stamp,.25,3);
                    if(t==100.6&&mode=="covered by shell"){
                        var shell=EyeBlock(revision,.25,15);
                        shell.Parts[0].Points=shell.Parts[0].Points.Select(p=>pose.ToDesktop(p)).ToArray();
                        shell.Parts.Add(part);geometry=shell;
                    }
                    if(t>=101.2&&mode=="substitution"){
                        local=EyeBlock(stamp,.28,3);var face=local.Parts[0];
                        face.Points=face.Points.Select(p=>p+new Vector3D(0,0,.39)).ToArray();
                    }
                    var frame=new SpatialRetina(pose,stamp).Observe(new RetinalField(32,32,RetinalAim.Centre,stamp),local,null,null,geometry);
                    trace.Observe(frame,memory);
                    if(t==100){
                        int band=frame.Source.Count(tag=>SpatialRetina.SurfaceGroup(tag)==15);
                        var reading=EyeEvidence.Read(frame);
                        groups=band>0&&frame.Pixels[15]==band&&frame.Pixels.Sum()==frame.Source.Length&&reading.Birds.Count==0&&reading.Forms.Count==1;
                    }
                    if(t==100.6)remembered=trace.Recalling;
                }
                bool scored=mode=="bough"||mode=="covered by shell"||mode=="substitution";
                Check(groups&&remembered==(mode!="shell only")&&memory.Supports.Count==(scored?1:0)&&
                    memory.Supports.All(s=>s.Evidence==1&&s.Matches==(mode=="substitution"?0:1)),
                    "Yuva dalı ve duvarı gerçek derinlikte ayrılıyor, kayıp veya yenilenen geometri belleği doğrulamıyor · "+mode);
            }
        }
        static byte ReturnSurface(int supplier,bool changed){
            if(supplier==0)return changed?(byte)3:(byte)2;
            if(supplier==1)return changed?(byte)15:SpatialRetina.NestBough;
            return changed?(byte)10:(byte)9;
        }
        static SpatialFrame SupportReturn(double t,int supplier,bool changed){
            var f=SupportView(t,ReturnSurface(supplier,changed),changed?3:2,0,t-.04,supplier==3?"other":"peer");
            f.HollowRevision=CameraEpoch;
            return f;
        }
        static void SupportReturnTiming(){
            int paths=0;
            var first=SupportView(1,2,2);var second=SupportView(1.3,2,2);
            var covers=new[]{SupportView(1.5,1,1),SupportView(2.5,1,1),SupportView(3.5,1,1)};
            foreach(double delay in new[]{.349,.35,.999,1,2.999,3})foreach(bool changed in new[]{false,true})
            foreach(int a in new[]{0,1,2,3})foreach(int b in new[]{0,1,2,3}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();
                memory.ScoreSupport(.5,true,.5);memory.ScoreSupport(1,false,.5);memory.ScoreSupport(3,true,.5);
                double expected=memory.ExpectSupport(delay);
                trace.Observe(first,memory);trace.Observe(second,memory);
                for(int i=0;i<delay;i++)trace.Observe(covers[i],memory);
                double t=1.5+delay;
                trace.Observe(SupportReturn(t,a,changed),memory);
                trace.Observe(SupportReturn(t+.80,b,changed),memory);
                if(a!=b){
                    if(memory.SupportContexts.Count!=0||!Near(trace.Expectation(memory)??-1,expected))
                        throw new Exception("Kaynak değişimi ilk dönüşün süresini veya doğrulamasını bozdu");
                    trace.Observe(SupportReturn(t+1.01,b,changed),memory);
                }
                int kind=delay<1?1:delay<3?2:3;
                double error=(changed?0:1)-expected;
                if(trace.Recalling||memory.SupportContexts.Count!=(delay<.35?0:1)||
                    memory.SupportContexts.Any(c=>c.Kind!=kind)||memory.Supports.Any(e=>
                        delay>=.35&&e.Kind==kind?!Near(e.Loss,.95*.25+error*error)||!Near(e.Evidence,1.95):e.Evidence!=1))
                    throw new Exception("Dalın ilk görünümüne ait beklenti yanlış puanlandı · "+delay+" / "+a+" / "+b);
                paths++;
            }
            Check(paths==192,"192 dizide örtülme ilk ölçülen dönüşte bitiyor, yeni kaynak kendi iki gözlemini gerektiriyor");
        }
        static void MixedSupportReturn(){
            int paths=0;
            var first=SupportView(1,2,2);var second=SupportView(1.3,2,2);var cover=SupportView(1.5,1,1);
            foreach(int a in new[]{0,1,2})foreach(int b in new[]{0,1,2})if(a!=b)
            foreach(bool changed in new[]{false,true})foreach(int pixels in new[]{1,2,3,4,5}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();
                trace.Observe(first,memory);trace.Observe(second,memory);trace.Observe(cover,memory);
                trace.Observe(SupportReturn(2.3,a,changed),memory);
                for(int n=0;n<2;n++){
                    var frame=SupportReturn(2.6+n*.25,a,changed);
                    int k=(SpatialFrame.H/2-1)*SpatialFrame.W+SpatialFrame.W/2-1;
                    var offsets=new[]{0,-1,1,-SpatialFrame.W,SpatialFrame.W};
                    for(int i=0;i<pixels;i++)frame.Source[k+offsets[i]]=ReturnSurface(b,changed);
                    trace.Observe(frame,memory);
                    if(n==0&&(memory.Supports.Count==1)!=(pixels==1))
                        throw new Exception("Dalın kenarındaki zorunlu ve fazladan pikseller karıştı · "+a+" / "+b+" / "+pixels);
                }
                if(memory.Supports.Count!=1||memory.Supports[0].Kind!=1||memory.Supports[0].Evidence!=1||
                    memory.Supports[0].Matches!=(changed?0:1))throw new Exception("Karışık görünümden tek tutarlı sonuç alınamadı");
                paths++;
            }
            Check(paths==60,"60 karma görünümde tek kenar pikseli doğrulamayı kesmiyor, gerekli yüzey değiştiğinde yeni kanıt bekleniyor");
        }
        static void ClosedSupportView(){
            int paths=0;
            foreach(double closure in new[]{.97,1}){
                var eyes=EyeSample(0,0,closure);eyes.PixelsPerUnit=65;
                var at=CameraEpoch.AddSeconds(2.4);var part=EyeBlock(at,.2,2).Parts[0];
                var peer=new WireScene{Session="peer",At=at,Vertices=part.Points,Colours=part.Colours,
                    Indices=part.Indices,Group=Enumerable.Repeat((byte)2,4).ToArray()};
                var blink=new SpatialRetina(eyes,at).Observe(new RetinalField(32,32,RetinalAim.Centre,at),
                    null,peer,null,EyeBlock(CameraEpoch,.2,SpatialRetina.NestBough));
                foreach(int supplier in new[]{1,2})foreach(bool screen in new[]{false,true})
                foreach(bool seen in new[]{false,true})foreach(bool changed in new[]{false,true})
                foreach(string mode in new[]{"same","withdrawn","replaced"}){
                    var trace=new SupportRecall();var memory=new ObjectContinuity();
                    int rail=screen?0:supplier;
                    trace.Observe(SupportReturn(1,rail,false),memory);trace.Observe(SupportReturn(1.3,rail,false),memory);
                    byte tag=screen?(byte)(supplier==1?15:8):(byte)1;
                    var cover=SupportView(1.5,tag,1,0,1.46);cover.HollowRevision=CameraEpoch;
                    trace.Observe(cover,memory);
                    if(seen)trace.Observe(SupportReturn(2.31,rail,changed),memory);
                    trace.Observe(blink,memory);
                    if(!trace.Recalling||memory.Supports.Count>0)throw new Exception("Kapalı göz kaynak kaybı veya doğrulama sayıldı");
                    var next=SupportReturn(2.61,rail,changed);
                    if(mode!="same"){
                        if(supplier==1)next.HollowRevision=mode=="withdrawn"?DateTime.MinValue:at;
                        else if(mode=="withdrawn"){next.HasMesh=false;next.MeshSession=null;next.MeshAt=DateTime.MinValue;}
                        else next.MeshSession="other";
                    }
                    trace.Observe(next,memory);
                    if(trace.Recalling!=(mode=="same")||memory.Supports.Count>0)
                        throw new Exception("Göz açılırken ilk görüntüde kaynak değişikliği veya doğrulama hatası");
                    trace.Observe(SupportReturn(2.88,rail,changed),memory);
                    if(memory.Supports.Count!=(mode=="same"?1:0)||memory.Supports.Any(e=>e.Kind!=(seen?1:2)||
                        e.Matches!=(changed?0:1)||e.Evidence!=1))throw new Exception("Kapak açıldığında dalın geçmişi karıştı");
                    paths++;
                }
            }
            Check(paths==96,"96 dizide tam kapanan göz ortak yüzeyin kaybı sayılmıyor, yeniden açıldığında kaynak tekrar denetleniyor");
        }
        static void MovingSupportSource(){
            foreach(bool changed in new[]{false,true})foreach(string mode in new[]{"fresh","replayed","new session",
                "local then remote","remote then local","one remote pixel","one local pixel","missing mesh"}){
                var trace=new SupportRecall();var memory=new ObjectContinuity();
                trace.Observe(SupportView(100,2,2),memory);trace.Observe(SupportView(100.3,2,2),memory);
                trace.Observe(SupportView(100.6,1,1),memory);
                byte local=changed?(byte)3:(byte)2,remote=changed?(byte)10:(byte)9;
                for(int n=0;n<2;n++){
                    double time=101.2+.4*n;
                    bool localPatch=mode=="one remote pixel"||mode=="local then remote"&&n==0||mode=="remote then local"&&n==1;
                    double? stamp=mode=="missing mesh"?(double?)null:mode=="fresh"||mode=="new session"?time:101.2;
                    var f=SupportView(time,localPatch?local:remote,changed?3:2,0,stamp,mode=="new session"&&n==1?"new":"peer");
                    if(mode=="one remote pixel"||mode=="one local pixel")
                        for(int y=79;y<101;y+=5)for(int x=138;x<184;x+=5)f.Source[y*SpatialFrame.W+x]=localPatch?remote:local;
                    trace.Observe(f,memory);
                }
                bool scored=mode=="fresh"||mode=="one remote pixel";
                Check(memory.Supports.Count==(scored?1:0)&&memory.Supports.All(s=>s.Evidence==1&&s.Matches==(changed?0:1)),
                    "Dalın dönüşünde görünümü doğrulayan yüzeyin kendi ölçüm saati kullanılıyor · "+mode+" / "+changed);
                if(mode=="new session"||mode=="remote then local"||mode=="local then remote"){
                    bool lastLocal=mode=="remote then local";
                    trace.Observe(SupportView(102,lastLocal?local:remote,changed?3:2,0,102,mode=="new session"?"new":"peer"),memory);
                    Check(memory.Supports.Count==1,"Yeni kaynaktan iki tutarlı ölçüm sonra dal belleği sonuç alıyor · "+mode);
                }
            }
        }
    }
}
