using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace Tunek
{
    public static partial class Checks
    {
        static void SpatialWithoutWindow(AviaryScene scene){
            var b=Fresh();var cortex=b.Mind.Vision.Spatial;
            var dir=Path.Combine(Path.GetTempPath(),"Tunek-NoView-"+Guid.NewGuid().ToString("N"));
            var own=Path.Combine(dir,"jako.p3d");
            var bridge=new SceneExchange(dir,Guid.NewGuid().ToString("N"),Path.Combine(dir,"other.p3d"));
            var signal=new SpatialInput(cortex,bridge);
            var context=System.Threading.SynchronizationContext.Current;
            try{
                System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                signal.Start();var start=DateTime.UtcNow;int seed=b.Seed;var action=b.Action;var intent=b.Mind.Intention;
                var field=new RetinalField(64,48,RetinalAim.Centre,start);
                signal.Camera(field);signal.Sample(scene,b,false,start);
                var frame=new DispatcherFrame();var check=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(12)};
                check.Tick+=delegate{if(cortex.Last!=null||(DateTime.UtcNow-start).TotalSeconds>2)frame.Continue=false;};
                check.Start();try{Dispatcher.PushFrame(frame);}finally{check.Stop();}
                Check(cortex.Active>0&&cortex.Last!=null&&!File.Exists(own)&&!cortex.Last.HasMesh,
                    "İzleme penceresi ve ekran izni olmadan görme hücreleri çalışır, paylaşım başlamaz");
                Check(seed==b.Seed&&action==b.Action&&intent==b.Mind.Intention,
                    "Görsel sinyali işlemek Jako adına davranış seçmez");
                signal.Suspend();Check(cortex.Last==null&&cortex.Active==0,"Görüş kesilince penceresiz çalışan duyu da temizlenir");
            }finally{
                signal.Clear();System.Threading.SynchronizationContext.SetSynchronizationContext(context);
                if(Directory.Exists(dir)&&!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir);
            }
        }
        static void GraspSurfaceChecks(){
            BranchEndOcclusion();
            BranchOcclusionDuringTransfer();
            MiddleOfLegOcclusion();
            InteriorSightLines();
            LowerLegOcclusion();
            ContactShadowAtEnds();
            LegFoldChecks();
            var leg=new LegRig();
            ClawProfileChecks();
            DigitProfileChecks(leg);
            var foot=new FootPose{X=.18,RemoteX=.18,RemoteWeight=1,RemoteRadius=.085,Grip=1};
            var hip=foot.Palm+new Vector3D(.02,.23,.015);
            var at=DateTime.UtcNow;var eyes=EyeSample(0);eyes.PixelsPerUnit=65;
            var reader=new SurfaceReader();byte[] initial=null;bool[] previousMask=null;
            foreach(var observer in new[]{new Vector3D(0,.35,.94),new Vector3D(0,.35,-.94)}){
                leg.Update(foot,hip,0,observer);
                var displayed=leg.Root.Children.Cast<GeometryModel3D>().ToArray();
                var full=leg.FullShape.Children.Cast<GeometryModel3D>().ToArray();
                var mask=displayed.Select(m=>m.Geometry==null).ToArray();
                Check(mask.Any(h=>h)&&full.All(m=>m.Geometry!=null)&&
                    displayed.Where((m,i)=>m.Geometry!=null&&m.Geometry!=full[i].Geometry).Any(),
                    "Dalın arkasındaki ve kısmen örtülü parmak parçalarının tam 3B biçimi korunuyor");
                Check(displayed.Select((m,i)=>m.Geometry==null||
                        (m.Transform.Transform(new Vector3D(1,0,0))-full[i].Transform.Transform(new Vector3D(1,0,0))).Length<1e-10).All(ok=>ok),
                    "Dal bir parmağı kısmen örtünce görünen bölümün deri yönü tam parmakla aynı kalır");
                var sample=new MeshFrame(at);reader.Add(sample,leg.FullShape,Matrix3D.Identity,1,false,null,null);
                var packet=SceneWire.Encode(sample,eyes,"04829ef5a00e4448a1a73cd5f66e9b12");
                if(initial==null){
                    var centre=foot.Palm-new Vector3D(0,.020+foot.RemoteRadius,0);
                    var eye=centre+new Vector3D(0,.10,-.50);
                    var lateral=new Vector3D(.03,0,0);
                    var rearView=new EyePose(eye-lateral,eye+lateral,new Vector3D(0,1,.20),0,0);
                    var camera=new RetinalField(32,32,RetinalAim.Centre,at);
                    var rail=AviaryGeometry.Part(AviaryGeometry.Tube(new[]{centre-new Vector3D(1,0,0),centre+new Vector3D(1,0,0)},
                        new[]{foot.RemoteRadius,foot.RemoteRadius},64),AviaryGeometry.ColorMaterial("#845f43"));
                    var withPerch=new MeshFrame(at);reader.Add(withPerch,rail,Matrix3D.Identity,2,false,null,null);
                    var oldView=new MeshFrame(at);oldView.Parts.AddRange(withPerch.Parts);
                    reader.Add(oldView,leg.Root,Matrix3D.Identity,1,false,null,null);
                    withPerch.Parts.AddRange(sample.Parts);
                    Func<MeshFrame,SpatialFrame> read=m=>new SpatialRetina(rearView,at).Observe(camera,m,null,null);
                    var uncut=read(sample);var old=read(oldView);var current=read(withPerch);
                    Check(current.Source.Where((s,k)=>s==1&&old.Source[k]==2).Any()&&
                        current.Source.Where((s,k)=>s==2&&uncut.Source[k]==1).Any(),
                        "Karşı göz kendi açısından açıkta kalan parmağı görüyor ve aradaki dal diğer kısmı örtüyor");
                }
                if(initial!=null)Check(!mask.SequenceEqual(previousMask)&&initial.SequenceEqual(packet),
                    "Masaüstüne ters yönden bakılınca örtülen parmaklar değişiyor, 3B ayak verisi aynı kalıyor");
                initial=packet;previousMask=mask;
            }
            foot.RemoteWeight=0;leg.Update(foot,hip,0,new Vector3D(0,.35,.94));
            Check(leg.Root.Children.Cast<GeometryModel3D>().Select((m,i)=>{
                var whole=(GeometryModel3D)leg.FullShape.Children[i];
                return m.Geometry==whole.Geometry&&m.Transform==whole.Transform;
            }).All(v=>v),"Ayrı pencerenin örtüşmesi kalktığında tüm parmaklar güncel tam pozuna dönüyor");
        }
        static void DigitProfileChecks(LegRig leg){
            int cases=0;
            foreach(int bone in new[]{2,5,6}){
                var whole=(MeshGeometry3D)((GeometryModel3D)leg.FullShape.Children[bone]).Geometry;
                int sides=bone==2?12:10,stride=sides+1;
                var rings=whole.Positions.Where((p,i)=>i%stride==0).Select(p=>p.Y).ToArray();
                var cuts=rings.Skip(1).Take(rings.Length-2).Concat(Enumerable.Range(1,63).Select(i=>i/64.0)).Distinct();
                foreach(double cut in cuts)foreach(bool tip in new[]{false,true}){
                    var part=LegRig.CutDigit(whole,sides,cut,tip);
                    var expected=rings.Where(y=>tip?y>cut:y<cut).Concat(new[]{cut}).OrderBy(y=>y).ToArray();
                    if(part.Positions.Count!=expected.Length*stride||part.TriangleIndices.Count!=(expected.Length-1)*sides*6)
                        throw new Exception("Parmak kesitinde halka eksik veya yinelenmiş");
                    for(int i=0;i<part.Positions.Count;i++){
                        var p=part.Positions[i];double y=expected[i/stride];
                        int hi=Array.FindIndex(rings,h=>h>=y);if(hi==0)hi=1;
                        double t=(y-rings[hi-1])/(rings[hi]-rings[hi-1]);
                        int upper=hi*stride+i%stride,lower=upper-stride;
                        var a=whole.Positions[lower];var uv=whole.TextureCoordinates[lower];
                        if((p-(a+t*(whole.Positions[upper]-a))).Length>1e-10||
                            (part.TextureCoordinates[i]-(uv+t*(whole.TextureCoordinates[upper]-uv))).Length>1e-10)
                            throw new Exception("Dalda örtülünce tırnak kalınlığı veya doku konumu değişti");
                    }
                    cases++;
                }
            }
            Check(cases>250,"Parmak ve tırnak iki uçtan örtülürken tüm görünen halkaların kalınlığı ve doku koordinatları korunuyor · "+cases);
        }
        static void LowerLegOcclusion(){
            var origin=new Point3D();var end=new Point3D(0,1,0);
            int partial=0,hidden=0,visible=0;
            var leg=new LegRig();var motion=new BirdMotion();
            foreach(bool reversed in new[]{false,true})foreach(double radius in new[]{.06,.12,.18})
            foreach(double slope in new[]{-.45,0,.45}){
                var b=Fresh();
                ProbeLanding(b,reversed?Place.Suluk:Place.Yemlik,reversed?Place.Yemlik:Place.Suluk,.78,21,motion);
                for(int phase=0;phase<=24;phase++){
                    PoseAt(b,.84+.16*phase/24);motion.Sample(b,b.ObservationTime,reversed);
                    var tr=FeedingPose.BodyTransform(motion);
                    for(int i=0;i<2;i++){
                        var foot=motion.Feet[i];foot.RemoteWeight=1;foot.RemoteX=motion.X;
                        foot.RemoteRadius=radius;foot.RemoteSlope=slope;
                        var hip=tr.Transform(new Point3D((i==0?-1:1)*.153,.125,.01));
                        foreach(int direction in new[]{-1,1}){
                            var eye=new Vector3D(0,.35,direction*.94);leg.Update(foot,hip,motion.Yaw,eye);
                            for(int j=0;j<2;j++){
                                var solid=(GeometryModel3D)leg.FullShape.Children[j];
                                var desktop=(GeometryModel3D)leg.Root.Children[j];
                                var a=solid.Transform.Transform(origin);var z=solid.Transform.Transform(end);
                                bool hideA=foot.BehindBranch(a,eye),hideZ=foot.BehindBranch(z,eye);
                                if(solid.Geometry==null||desktop.Transform!=solid.Transform)throw new Exception("Fiziksel bacak kayboldu");
                                if(hideA&&hideZ){
                                    if(desktop.Geometry!=null)throw new Exception("Dalın arkasındaki bacak önde göründü");
                                    hidden++;
                                }else if(hideA!=hideZ){
                                    var mesh=desktop.Geometry as MeshGeometry3D;
                                    if(mesh==null||mesh==solid.Geometry)throw new Exception("Dal kenarında bacak tam veya kayıp göründü");
                                    double cut=hideA?mesh.Positions.Min(p=>p.Y):mesh.Positions.Max(p=>p.Y);
                                    if(foot.BehindBranch(a+(z-a)*cut,eye)||
                                        !foot.BehindBranch(a+(z-a)*(cut+(hideA?-1:1)/512.0),eye))
                                        throw new Exception("Bacak kesiti dalın görünen kenarına oturmadı");
                                    partial++;
                                }else visible++;
                            }
                        }
                    }
                }
            }
            Check(partial>0&&visible>0&&partial+hidden+visible==3600,
                "İnişlerde iki bakış yönünden 3.600 bacak parçası incelendi, "+partial+" kısmi örtüşme dal kenarına oturdu");
            var lowFoot=new FootPose{Grip=1,RemoteWeight=1,RemoteRadius=.16};
            var centre=lowFoot.Palm-new Vector3D(0,.020+lowFoot.RemoteRadius,0);
            foreach(int direction in new[]{-1,1}){
                var eye=new Vector3D(0,.35,direction*.94);
                var hip=centre+new Vector3D(.02,-.05,-direction*.21);
                leg.Update(lowFoot,hip,0,eye);
                var thigh=(GeometryModel3D)leg.Root.Children[0];var whole=(GeometryModel3D)leg.FullShape.Children[0];
                if(!lowFoot.BehindBranch(hip,eye)||!lowFoot.BehindBranch(whole.Transform.Transform(end),eye)||
                    thigh.Geometry!=null||whole.Geometry==null)throw new Exception("Dal bacak parçasının tamamını örtemedi");
                lowFoot.RemoteWeight=0;leg.Update(lowFoot,hip,0,eye);
                if(thigh.Geometry!=whole.Geometry)throw new Exception("Dal ayrıldıktan sonra bacak görünmedi");
                lowFoot.RemoteWeight=1;
            }
            Check(true,"İki ters açıdan bütünüyle örtülen bacak masaüstünde kayboluyor, fiziksel ağ korunuyor ve dal ayrılınca görünüm geri geliyor");
        }
        static void MiddleOfLegOcclusion(){
            var leg=new LegRig();int poses=0;
            foreach(int side in new[]{-1,1})foreach(double yaw in new[]{-18.0,12.0})
            foreach(double position in new[]{.20,.47,.77})foreach(double width in new[]{.025,.11}){
                var foot=new FootPose{Grip=1,RemoteWeight=1,RemoteRadius=.16};
                var centre=foot.Palm-new Vector3D(0,.18,0);var eye=new Vector3D(0,.35,side*.94);
                var hip=centre+new Vector3D(.08,-.05,-side*.21);
                leg.Update(foot,hip,yaw,eye);
                var solid=(GeometryModel3D)leg.FullShape.Children[0];
                var hock=solid.Transform.Transform(new Point3D(0,1,0));
                double x=hip.X+(hock.X-hip.X)*position,margin=Math.Abs(hock.X-hip.X)*width;
                foot.RemoteLeft=x-margin;foot.RemoteRight=x+margin;
                leg.Update(foot,hip,yaw,eye);
                var displayed=(GeometryModel3D)leg.Root.Children[0];
                var mesh=displayed.Geometry as MeshGeometry3D;
                if(foot.BehindBranch(hip,eye)||foot.BehindBranch(hock,eye)||
                    !foot.BehindBranch(hip+(hock-hip)*position,eye))throw new Exception("Test kesiti dala oturmadı");
                if(mesh==null||mesh==solid.Geometry||displayed.Transform!=solid.Transform||
                    mesh.Positions.Min(p=>p.Y)!=0||mesh.Positions.Max(p=>p.Y)!=1)
                    throw new Exception("İki ucu görünen bacağın ortası dalın üzerinden geçiyor");
                for(int i=0;i<mesh.TriangleIndices.Count;i+=3){
                    double first=mesh.Positions[mesh.TriangleIndices[i]].Y;
                    double second=mesh.Positions[mesh.TriangleIndices[i+1]].Y,third=mesh.Positions[mesh.TriangleIndices[i+2]].Y;
                    if(Math.Min(first,Math.Min(second,third))<position+width-1e-10&&
                        Math.Max(first,Math.Max(second,third))>position-width+1e-10)
                        throw new Exception("Üçgen dalın iki yanındaki ayrı yüzeyleri birleştirdi");
                }
                poses++;
            }
            Check(poses==24,"24 duruşta dal bacağın yalnız ortasını örtüyor, her iki görünür uç yerinde kalıyor");
        }
        static void InteriorSightLines(){
            var random=new Random(93151);int visible=0,hidden=0;
            Func<double> offset=()=>random.NextDouble()*.7-.35;
            foreach(double slope in new[]{-.45,0,.45})foreach(double radius in new[]{.02,.08,.15})
            foreach(var eye in new[]{new Vector3D(0,.35,1),new Vector3D(-.6,.41,-1),new Vector3D(.8,-.4,.1),
                new Vector3D(1,slope,0),new Vector3D(-1,-slope,0)}){
                var branch=new BranchView(new Point3D(.02,.05,-.03),slope,radius,-.13,.14,eye);
                for(int trial=0;trial<125;trial++){
                    var a=new Point3D(offset(),offset(),offset());var z=new Point3D(offset(),offset(),offset());
                    if(branch.Hides(a)||branch.Hides(z))continue;
                    var span=z-a;int spot=branch.HiddenInterior(a,span,512);
                    bool any=false;
                    for(int i=1;i<512&&!any;i++)any=branch.Hides(a+span*(i/512.0));
                    if(any!=(spot>=0)||spot>=0&&!branch.Hides(a+span*(spot/512.0)))
                        throw new Exception("Dal izdüşümü açık uçlu kesitin içindeki örtüşmeyi kaçırdı · "+eye+" / "+trial);
                    if(any)hidden++;else visible++;
                }
            }
            Check(hidden>400&&visible>2000,"Eğik ve eksene paralel ışınlarda iç kesit taraması 511 noktalı örnekle uyuşuyor · örtülü "+hidden+", açık "+visible);
        }
        static void LegFoldChecks(){
            var leg=new LegRig();var foot=new FootPose{Grip=.7,Lift=.1};var palm=foot.Palm;
            var thigh=(GeometryModel3D)leg.FullShape.Children[0];var shin=(GeometryModel3D)leg.FullShape.Children[1];
            var segments=new[]{thigh,shin};
            var eye=new Vector3D(0,.35,.94);var origin=new Point3D();var end=new Point3D(0,1,0);
            foreach(double yaw in new[]{-135.0,-54,0,54,135}){
                double rad=yaw*Math.PI/180;var back=new Vector3D(-Math.Sin(rad),0,-Math.Cos(rad));
                var side=new Vector3D(Math.Cos(rad),0,-Math.Sin(rad));
                foreach(double drift in new[]{0.0,.07}){
                    Point3D? previous=null;
                    var lateral=new Vector3D[2];var axes=new Vector3D[2];
                    for(int step=-110;step<=110;step++){
                        double a=step*Math.PI/180;var axis=back*Math.Sin(a)+new Vector3D(0,-Math.Cos(a),0)+drift*side;
                        axis.Normalize();var hip=palm-.24*axis;leg.Update(foot,hip,yaw,eye);
                        var hock=thigh.Transform.Transform(end);
                        for(int j=0;j<segments.Length;j++){
                            var bone=segments[j];
                            var across=bone.Transform.Transform(new Vector3D(1,0,0));across.Normalize();
                            var along=bone.Transform.Transform(new Vector3D(0,1,0));along.Normalize();
                            if(Math.Abs(Vector3D.DotProduct(across,along))>1e-10||previous.HasValue&&
                                (across-lateral[j]).Length>(along-axes[j]).Length+1e-8)
                                throw new Exception("Deri ve pullar bacak bükülmesinden daha hızlı döndü · "+yaw+" / "+step);
                            lateral[j]=across;axes[j]=along;
                        }
                        if(!(Math.Abs((hock-hip).Length-.13)<1e-10&&Math.Abs((palm-hock).Length-.13)<1e-10&&
                            (shin.Transform.Transform(origin)-hock).Length<1e-10&&(shin.Transform.Transform(end)-palm).Length<1e-10&&
                            (!previous.HasValue||(hock-previous.Value).Length<.004)))
                            throw new Exception("Bacak katlanması eklem uzunluğunu veya yön sürekliliğini kaybetti · "+step);
                        previous=hock;
                    }
                }
                foreach(double d in new[]{0.0,1e-8,.24,.259999,.26,.27}){
                    var hip=palm-new Vector3D(0,-d,0);leg.Update(foot,hip,yaw,eye);
                    var hock=thigh.Transform.Transform(end);double length=Math.Max(.13,.5*d);
                    if(!(Math.Abs((hip-hock).Length-length)<1e-10&&Math.Abs((palm-hock).Length-length)<1e-10&&
                        (d<.26||(hock-(hip+.5*(palm-hip))).Length<1e-10)))
                        throw new Exception("Tam uzanma veya tam katlanmada ayak geometrisi tutarsız");
                }
                Check(true,"Ayak öne ve arkaya yükselirken bacak eklemi sürekli kalıyor, iki parça erişim sınırına dek boyunu koruyor · "+yaw);
            }
        }
        static void ContactShadowAtEnds(){
            var shadow=new PerchContact();var foot=new FootPose{Grip=1,Load=.5};
            var mesh=(MeshGeometry3D)shadow.Model.Geometry;
            var brush=((DiffuseMaterial)shadow.Model.Material).Brush;
            foreach(int side in new[]{-1,1}){
                foreach(double fromEnd in new[]{-.120,-.050,0,.050,.1078,.1082,.1076,0,-.120}){
                    foot.X=side*(PerchSurface.HalfLength+fromEnd);shadow.Update(foot);
                    if(fromEnd>=.108){
                        if(brush.Opacity!=0)throw new Exception("Dal bittikten sonra temas gölgesi var");
                        continue;
                    }
                    double lo=Math.Max(-PerchSurface.HalfLength,foot.X-.108);
                    double hi=Math.Min(PerchSurface.HalfLength,foot.X+.108);
                    if(brush.Opacity<=0||!Near(mesh.Positions.Min(p=>p.X),lo)||!Near(mesh.Positions.Max(p=>p.X),hi))
                        throw new Exception("Gölgenin boyu ahşapta kalan ayak genişliğiyle uyuşmuyor");
                    for(int i=0;i<mesh.Positions.Count;i++){
                        var p=mesh.Positions[i];double u=(p.X-foot.X+.108)/.216;
                        if(!Near(u,mesh.TextureCoordinates[i].X)||!Near(PerchSurface.RadialError(p),.0014))
                            throw new Exception("Dal ucunda gölge yüzeyden veya ayaktan ayrıldı");
                    }
                }
                shadow.Update(foot,false);bool noSupport=brush.Opacity==0;
                foot.Lift=.18;shadow.Update(foot);bool lifted=brush.Opacity==0;
                foot.Lift=0;shadow.Update(foot);
                Check(noSupport&&lifted&&brush.Opacity>0,"Dal ucunda temas gölgesi yalnız ahşap üzerinde kalıyor ve ayak kalkınca sönüyor · "+side);
                foot.X=side*(PerchSurface.HalfLength-.08);
                foot.ReleaseShift=new Vector3D(side*.003,0,0);
                shadow.Update(foot,true,side*.01);
                double centre=side*(PerchSurface.HalfLength-.067);
                Check(mesh.Positions.Select((p,i)=>Near((p.X-centre+.108)/.216,mesh.TextureCoordinates[i].X)&&
                    Math.Abs(p.X)<=PerchSurface.HalfLength+1e-10).All(ok=>ok)&&
                    Near(foot.X,side*(PerchSurface.HalfLength-.08)),"Dal ucunda ayak ve sahne kayması gölgede yalnız birer kez hesaba katılıyor · "+side);
                foot.ReleaseShift=new Vector3D();
            }
        }
        static void BranchOcclusionDuringTransfer(){
            int rays=0;
            foreach(double slope in new[]{-.45,.2,.45})foreach(double x in new[]{-.18,.24})
            foreach(double radius in new[]{.06,.12})foreach(int side in new[]{-1,1}){
                var foot=new FootPose{RemoteX=.03,RemoteWeight=1,RemoteRadius=radius,
                    RemoteSlope=slope,RemoteLeft=-.26,RemoteRight=.31};
                var anchor=PerchSurface.Surface(foot.RemoteX,0);
                var centre=new Point3D(x,anchor.Y+(x-foot.RemoteX)*slope-radius,PerchSurface.CentreZ(foot.RemoteX));
                var gaze=new Vector3D(0,.35,side*.94);gaze.Normalize();
                var across=new Vector3D(0,gaze.Z,-gaze.Y);
                foreach(double weight in new[]{.99,.995,1.0})foreach(int edge in new[]{-1,1})
                foreach(double offset in new[]{-.00002,.00002}){
                    foot.RemoteWeight=weight;
                    var p=centre-.20*gaze+(edge*(radius+offset))*across;
                    if(foot.BehindBranch(p,gaze)!=(offset<0))throw new Exception("Parmak yükü değişince sabit dalın kenarı yer değiştirdi");
                    rays++;
                }
            }
            Check(rays==288,"288 eğik bakışta yük ayağa aktarılırken sabit dalın iki kenarı aynı yerde kalıyor");
        }
        static void BranchEndOcclusion(){
            var foot=new FootPose{X=0,RemoteX=0,RemoteWeight=1,RemoteRadius=.085,RemoteLeft=-.2,RemoteRight=.3,Grip=1};
            var origin=foot.Palm-new Vector3D(0,.020+foot.RemoteRadius,0);
            foreach(double slope in new[]{-.3,0,.3})foreach(int side in new[]{-1,1}){
                foot.RemoteSlope=slope;
                double end=side<0?foot.RemoteLeft:foot.RemoteRight;
                Func<double,double,Point3D> point=(dx,z)=>{
                    double x=end+side*dx;
                    return new Point3D(x,origin.Y+x*slope,origin.Z+z);
                };
                var ahead=new Vector3D(0,0,1);
                var into=new Vector3D(-side,-side*slope,0);
                bool visibleBeyond=!foot.BehindBranch(point(.04,-.18),ahead);
                bool throughMiddle=foot.BehindBranch(point(-.04,-.18),ahead);
                bool throughCap=foot.BehindBranch(point(.04,0),into)&&!foot.BehindBranch(point(.04,.18),into);
                bool diagonal=foot.BehindBranch(point(.04,-.18),into+ahead)&&
                    !foot.BehindBranch(point(-.04,-.18),ahead-into);
                Check(visibleBeyond&&throughMiddle&&throughCap&&diagonal,
                    "Yan ve eğik görüşte parmak yalnız sonlu dal hacminin arkasında örtülüyor · "+side+" / "+slope);
            }
        }
        static void SceneWireChecks(AviaryScene scene){
            GraspSurfaceChecks();
            var at=DateTime.UtcNow;var eyes=scene.ReadEyes();
            eyes.Desktop=new Point(-1000,365);eyes.PixelsPerUnit=148.2;
            var parts=scene.SampleSurfaces(new SurfaceReader(),eyes,at);
            const string session="04829ef5a00e4448a1a73cd5f66e9b12";
            var data=SceneWire.Encode(parts,eyes,session);
            var wire=SceneWire.Decode(data,session,at);
            Check(wire!=null&&wire.Group.Distinct().Count()==6&&wire.Vertices.Length==parts.Parts.Sum(p=>p.Points.Length)&&
                wire.Indices.Length==parts.Parts.Sum(p=>p.Indices.Length),"P3D1 gerçek duruşu, tünek, iki kap ve iki içerik grubunu üçgen kaybetmeden aktarır");
            double error=0;int n=0;
            foreach(var part in parts.Parts)foreach(var p in part.Points){
                var world=eyes.Origin+eyes.FromDesktop(wire.Vertices[n++]);
                error=Math.Max(error,(world-p).Length*eyes.PixelsPerUnit);
            }
            Check(error<.001,"Negatif koordinatlı ekran ve ölçek dönüşümünde bütün köşelerin hatası binde bir pikselden düşük");
            var oblique=eyes.FromJuli(new Point3D(10,109,30),100)-eyes.FromJuli(new Point3D(10,100,0),100);
            Check(Near(oblique.Y,0)&&Near(oblique.Z*eyes.PixelsPerUnit,30),"Juli modelinde derinliğin ekrana düşen 0,30 eğimi geri alınır");
            Check(SceneWire.Decode(data,new string('0',32),at)==null&&SceneWire.Decode(data,session,at.AddSeconds(3.01))==null&&
                SceneWire.Decode(data,session,at.AddSeconds(-1))==null,"Başka oturum, gelecek ve eski model kareleri reddedilir");
            var changed=(byte[])data.Clone();changed[67]=9;
            Check(SceneWire.Decode(changed,session,at)==null&&SceneWire.Decode(new byte[51],session,at)==null,"Geçersiz yüzey grubu ve kesik başlık reddedilir");
            Array.Copy(data,changed,data.Length);Buffer.BlockCopy(BitConverter.GetBytes(float.NaN),0,changed,52,4);
            Check(SceneWire.Decode(changed,session,at)==null,"Sonlu olmayan yüzeyler izdüşüme ulaşmaz");
            Array.Copy(data,changed,data.Length);Buffer.BlockCopy(BitConverter.GetBytes(-1),0,changed,data.Length-4,4);
            Check(SceneWire.Decode(changed,session,at)==null,"Bozuk üçgen indisi geçersizdir");
            var sensor=EyeSample(0);var camera=new RetinalField(10,10,RetinalAim.Centre,at);
            Func<double,int,int,MeshPart> triangle=(z,c,g)=>new MeshPart{Kind=g,Indices=new[]{0,1,2},Colours=new[]{c,c,c},
                Points=new[]{new Point3D(-.6,-.4,z),new Point3D(.6,-.4,z),new Point3D(0,.4,z)}};
            var near=triangle(1,0x00ff00,5);var far=triangle(2,0xff0000,4);
            var side=new MeshFrame(at);side.Parts.Add(far);side.Parts.Add(near);
            var incoming=SceneWire.Decode(SceneWire.Encode(side,sensor,session),session,at);
            var feed=new SpatialRetina(sensor,at).Observe(camera,null,incoming,null);
            int centre=SpatialFrame.W*(SpatialFrame.H/2)+SpatialFrame.W/2;
            Check(feed.HasMesh&&feed.Source[centre]==12&&feed.Pixels[11]==0&&feed.Bgr[centre*4+1]==255&&Near(feed.Distance[centre],1),
                "Yakındaki yüzey arkadaki kabı örter, etiketler yalnız gerçekten görünen pikselleri sayar");
            var own=new MeshFrame(at);own.Parts.Add(triangle(.5,0x0000ff,3));
            var blocked=new SpatialRetina(sensor,at).Observe(camera,own,incoming,null);
            Check(blocked.Source[centre]==3&&blocked.Pixels[12]==0&&blocked.Bgr[centre*4]==255,
                "Jako ve komşunun üçgenleri aynı derinlik sınamasından geçer");
            var empty=new SpatialRetina(sensor,at.AddSeconds(4)).Observe(camera,null,incoming,null);
            Check(!empty.HasMesh&&empty.Pixels[12]==0,"Eski komşu yüzeyi 3B olarak tekrar kullanılamaz");
            var cortex=new SpatialVision();cortex.Receive(blocked,at);
            var next=at.AddMilliseconds(100);
            var lit=new SpatialRetina(sensor,next).Observe(camera,null,incoming,null);
            Check(cortex.Receive(lit,next)&&cortex.On.Max()>.3&&cortex.Nearness.Max()>0&&!cortex.Receive(lit,next),
                "Renk ve uzaklık verisi görsel hücrelere ulaşır, tek örnek iki kez işlenmez");
            var dir=Path.Combine(Path.GetTempPath(),"Tunek-P3D-"+Guid.NewGuid().ToString("N"));
            var bridge=new SceneExchange(dir,session,Path.Combine(dir,"other.p3d"));
            try{
                var rev=bridge.Revision;bridge.Send(parts,eyes,rev);
                string name=Path.Combine(dir,"jako.p3d");
                Check(File.Exists(name)&&File.ReadAllBytes(name).SequenceEqual(data),"Ortak dosya yalnız sahne köşeleri ve üçgenleri taşır");
                bridge.Withdraw();bridge.Send(parts,eyes,rev);
                Check(!File.Exists(name),"İzin kapanınca gecikmiş bir yazıcı eski oturumun dosyasını geri getiremez");
            }finally{bridge.Withdraw();if(Directory.Exists(dir)&&!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir);}
        }
    }
}
