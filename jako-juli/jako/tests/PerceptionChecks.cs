using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void MultipleBirds(BirdDetector detector,Bitmap pose)
        {
            using(var desktop=new Bitmap(1100,640)){
                var boxes=new[]{new Rectangle(65,100,147,153),new Rectangle(456,310,175,180),new Rectangle(825,120,164,169)};
                using(var g=Graphics.FromImage(desktop)){g.Clear(Color.Beige);foreach(var box in boxes)g.DrawImage(pose,box);}
                var all=detector.FindAll(desktop,CancellationToken.None);
                Check(all.Length==3&&boxes.All(b=>all.Any(t=>b.Contains(Point.Round(t.Centre)))),"Üç ayrı kuş görüntüsü üç konumda bulunuyor, örtüşen tarama bölgeleri aynı kuşu çoğaltmıyor");
                ScreenSense.Mask(desktop,new Rectangle(0,0,1100,640),new[]{boxes[1]});
                var peers=detector.FindAll(desktop,CancellationToken.None);
                var sense=new ScreenSense();sense.ObserveAll(peers);sense.ObserveAll(peers.Reverse().ToArray());
                var visible=sense.Visible;
                Check(visible.Length==2&&visible.All(v=>!boxes[1].Contains(Point.Round(v.Sight.Centre))),"Jako kendini kendi görüntüsünden çıkarınca diğer iki papağan ayrı ayrı görülüyor");
                var bird=Fresh();var attention=bird.Attention.Flock;var looked=new System.Collections.Generic.HashSet<int>();
                for(int i=0;i<32;i++){
                    bird.Time+=6;var selected=attention.Attend(bird,visible);
                    if(selected!=null)looked.Add(selected.Id);
                }
                Check(looked.Count==2,"Aynı anda görünen iki kuşun ikisi de zaman içinde Jako’nun dikkatini çekebiliyor");
                sense.ObserveAll(new[]{peers[0]});var remaining=sense.Visible;
                var focus=attention.Attend(bird,remaining);
                Check(remaining.Length==1&&remaining[0].Sight.Bounds==peers[0].Bounds&&
                    (focus==null?attention.Focus<0:focus==remaining[0]&&attention.Focus==focus.Id),
                    "Biri gözden kaybolduğunda yalnız kalan kuş görünür ve etkin dikkat kaybolan kuşa bağlı kalmaz");
                sense.ObserveAll(new ParrotSight[0]);attention.Attend(bird,sense.Visible);
                Check(!sense.Seen&&attention.Focus<0,"Son kuş kaybolduğunda güncel sosyal hedef kalmıyor");
            }
        }
        static void PeerExperience()
        {
            var bird=Fresh();var social=bird.Attention.Flock;var colors=new double[10];colors[1]=1;
            var peer=new PeerTrack{Id=1,Hits=3,Sight=new ParrotSight{Bounds=new Rectangle(50,30,90,120),Colors=colors}};
            var only=new[]{peer};bird.Action=Act.Bakiniyor;
            for(int i=0;i<12;i++){
                bird.Time+=7;peer.Motion=0;social.Attend(bird,only);social.BeginAction(bird,SocialCircuit.Call);
                bird.Time+=5;peer.Motion=.9;social.Attend(bird,only);
            }
            double responded=social.ReplyBias;
            for(int i=0;i<22;i++){
                bird.Time+=7;peer.Motion=0;social.Attend(bird,only);social.BeginAction(bird,SocialCircuit.Call);
                bird.Time+=5;social.Attend(bird,only);
            }
            Check(responded>.45&&social.ReplyBias<.10,"Jako’nun sesinden sonra görülen hareket ve tekrarlayan sessiz duruş farklı çağrı beklentileri oluşturuyor");
            double trials=bird.Mind.Peers.Known[0].Trials;social.BeginAction(bird,SocialCircuit.Call);
            var duplicate=new PeerTrack{Id=2,Sight=peer.Sight};bird.Time+=3;social.Attend(bird,new[]{peer,duplicate});bird.Time+=5;social.Attend(bird,only);
            Check(bird.Mind.Peers.Known[0].Trials==trials,"İkinci kuş girince belirsiz hareket birinci kuşa yanıt olarak yazılmıyor");
            Life.AdvanceAway(bird,10);
            Check(social.Focus<0&&bird.Mind.Peers.Known.Count==1,"Kapalı sürede görsel iz kapanıyor, edinilen tüy görünümü hafızada kalıyor");
        }
        static void PerchAndFloor(){
            var bird=Fresh();var habits=bird.Mind.Perching;bird.Action=Act.Bakiniyor;bird.Stress=.10;
            bird.Water=25;bird.Energy=130;bird.Time=1300;bird.LastDrop=0;bird.Feces=.35;bird.Urate=.07;bird.Liquid=.20;
            bird.Mind.Intention=Intent.Look;bird.Station=Place.Oyuncak;
            for(int i=0;i<15;i++)habits.Relieved(bird);
            int options=0;bird.Station=Place.Bulusma;
            for(int i=0;i<80;i++){habits.Choose(bird);if(habits.Destination==(int)Place.Oyuncak)options++;}
            Check(options>12&&options<80,"Sakin tekrarlar olunca bir yer tercih edilebiliyor, seçim zorunlu hale gelmiyor");
            bird.Time=3200;bird.Duration=30;bird.Action=Act.Dinleniyor;Life.Advance(bird,1);
            Check(bird.Traces.Count==1&&Math.Abs(bird.Traces[0].X-Life.X(Place.Bulusma))<.001,"Acil boşaltım tanıdık yere ulaşmayı beklemeden bulunulan yerde oluyor");
            foreach(double x in new[]{PerchFurniture.FoodX,PerchFurniture.WaterX}){
                double nearest=10;
                for(int i=0;i<=40;i++)for(int j=0;j<48;j++){
                    var wood=PerchSurface.Surface(x+PerchFurniture.RimRadius*(i/20.0-1),j*Math.PI/24);
                    nearest=Math.Min(nearest,Math.Sqrt(Math.Pow(wood.X-x,2)+Math.Pow(wood.Z-PerchFurniture.DishZ,2)));
                }
                Check(nearest>PerchFurniture.RimRadius+.035,"Dal ile kabın dış duvarı arasında fiziksel açıklık var");
            }
        }
        static void VisibleBowls(AviaryScene scene,Bird bird){
            scene.SetCamera(new Point3D(0,1.27,0),6.32,0,21);
            var left=scene.BranchTip(false);var right=scene.BranchTip(true);
            Check(left.X>=0&&right.X<=scene.ActualWidth&&right.X-left.X>scene.ActualWidth*.90
                &&Math.Abs(left.Y-right.Y)<scene.ActualHeight*.12,"Paylaşılan dal uçları kameranın çizdiği dal açıklığıyla örtüşüyor");
            for(int state=0;state<2;state++){
                bird.Bowl=new[]{state==0?22.0:0,0,0};bird.WaterBowl=state==0?28:0;scene.Pose(bird);
                int food=0,water=0;
                foreach(double x in new[]{PerchFurniture.FoodX,PerchFurniture.WaterX}){
                    var target=PerchFurniture.Contents(bird,x>0);
                    var centre=((System.Windows.Media.Media3D.ModelVisual3D)scene.Children[0]).TransformToAncestor(scene).Transform(target);
                    for(int i=-42;i<=42;i+=3)for(int j=-17;j<=17;j+=2){
                        var what=scene.ContentsAt(new System.Windows.Point(centre.X+i,centre.Y+j));
                        if(what==Place.Yemlik)food++;if(what==Place.Suluk)water++;
                    }
                }
                Console.WriteLine("    Masaüstü açısından yem / su yüzey örnekleri "+food+" / "+water);
                Check(state==0?food>=20&&water>=20:food==0&&water==0,state==0?"Yem ve su varsayılan masaüstü açısından doğrudan görünüyor":"Gerçekten boş iki kapta içerik çizilmiyor");
            }
        }
        static void VoluntaryFlightAndFeeding()
        {
            var bird=Fresh();var travel=bird.Mind.Travel;bird.Station=Place.Yemlik;bird.Water=18;bird.Energy=110;
            var seeds=new Random(3051);int rested=0,tired=0;
            for(int i=0;i<128;i++){int seed=seeds.Next();
                bird.Seed=seed;bird.Fatigue=.10;if(travel.Begin(bird,Place.Suluk)==Act.Ucuyor)rested++;
                bird.Seed=seed;bird.Fatigue=.93;if(travel.Begin(bird,Place.Suluk)==Act.Ucuyor)tired++;
            }
            Console.WriteLine("    Aynı 128 yolculukta uçuş, dinç / yorgun: "+rested+" / "+tired);
            Check(rested>tired+30&&rested>0&&tired<128,"Aynı yolculukta yorgunluk uçuş seçimini değiştiriyor");
            var living=Fresh();living.WaterBowl=40;living.Bowl[0]=38;int flights=0,walks=0;
            for(int i=0;i<21600;i++){
                var old=living.Action;Life.Advance(living,1);
                if(living.Action!=old){if(living.Action==Act.Ucuyor)flights++;if(living.Action==Act.Yuruyor)walks++;}
            }
            Console.WriteLine("    Altı saatte bağımsız uçuş / yürüyüş: "+flights+" / "+walks);
            Check(flights>0&&walks>0&&living.Mind.Travel.Experience.Sum()>0,"Kuş kendi gündelik kararlarından hem uçuş hem yürüyüş başlatıyor ve yolculuk sonuçlarını kaydediyor");
            Check(living.Mind.Travel.Motor.Landings>0&&living.Mind.Travel.Motor.BrakeWeights.Any(w=>Math.Abs(w)>.0001),
                "Gündelik kararlarla başlayan uçuşlar çizim gerektirmeden motor belleği eğitiyor");
            var motion=new BirdMotion();bird.Action=Act.Yiyor;bird.Station=Place.Yemlik;bird.Duration=14;
            bool chewed=false,held=false,contact=false,quiet=false;
            for(int i=0;i<230;i++){
                double age=i/25.0;bird.Elapsed=(int)age;bird.Fraction=age-bird.Elapsed;bird.Time=200+bird.Elapsed;
                motion.Sample(bird,200+age,true);chewed|=motion.Dip<.2&&motion.Gape>4;
                held|=motion.Dip<.55&&motion.Carry>.5;contact|=motion.Dip>.99&&motion.HeadReach>.03;
                quiet|=FeedingPose.Mouthful(bird,bird.Elapsed)==0;
            }
            Check(held&&chewed&&contact&&quiet,"Gaga yem düzeyine uzanıyor, lokmayı kaldırıp işliyor ve her saniye yem eksilmiyor");
            bird.Action=Act.Iciyor;bird.Station=Place.Suluk;bool sip=false,swallowed=false;
            for(int i=1;i<200;i++){
                double age=i/25.0;bird.Elapsed=(int)age;bird.Fraction=age-bird.Elapsed;bird.Time=200+bird.Elapsed;
                motion.Sample(bird,200+age,false);sip|=motion.Dip>.99&&motion.Gape>1;swallowed|=motion.Dip<.05&&motion.HeadTilt<-13;
                if(motion.Carry!=0)throw new Exception("Su içerken gaga yem taşıdı");
            }
            Check(sip&&swallowed,"Yudum alırken gaga suda çalışıyor ve baş kaldırıldığında yutma pozu oluşuyor");
            var marks=Enumerable.Range(0,20).Select(i=>DroppingDrawing.Landing(new Trace{At=6000+i*1375,X=.47})).ToArray();
            Check(marks.Distinct().Count()>16,"Aynı tünekte farklı boşaltımlar kayıt zamanı büyüyünce de farklı iz bırakıyor");
        }
        static readonly DateTime CameraEpoch=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
        static void CameraView(Bird bird,RoomItem[] items,double delay=0,TimeSpan? device=null){
            var received=CameraEpoch.AddSeconds(bird.Time+bird.Fraction);
            bird.Attention.Language.See(bird,items,received.AddSeconds(-delay),received,device);
        }
        static void ObjectWithoutSpeech(string dir)
        {
            VisualTiming(dir);
            var bird=Fresh();bird.Action=Act.Bakiniyor;bird.Water=3;bird.ExploreNeed=.8;
            var scene=bird.Attention.Language;var vision=bird.Mind.Vision;
            var cup=new[]{new RoomItem{Class=41,X=.55,Y=.2}};
            double learned=0;
            for(int i=0;i<32;i++){
                bird.Time+=35;CameraView(bird,cup);bird.Time++;CameraView(bird,cup);
                if(i<10){bird.Time++;scene.Mark(bird,Surrounding.Water);}
                for(int second=0;second<10;second++){bird.Time++;CameraView(bird,cup);scene.Tick(bird);}
                bird.Time++;CameraView(bird,new RoomItem[0]);
                if(i==9)learned=vision.Interest(bird,41,1);
            }
            double extinct=vision.Interest(bird,41,1);
            Check(learned>.38&&extinct<learned*.38&&bird.Mind.Language.Entries.Count==0,"Konuşma olmadan fincan ve su olayını öğreniyor, su gelmemeye başlayınca beklenti azalıyor");
            bird.Time+=50;var fresh=vision.Interest(bird,78,1);
            for(int i=0;i<24;i++){vision.Appear(78,bird.Time);bird.Time+=30;}
            Check(vision.Interest(bird,78,1)<fresh*.15,"Sürekli karşılaşılan ve sonucu olmayan nesne giderek daha az ilgi çekiyor");
            var rig=new NeckBend();var p=FeedingPose.Neck+new Vector3D(0,0,-.26);var mat=Matrix3D.Identity;
            mat.RotateAt(new Quaternion(new Vector3D(0,1,0),72),FeedingPose.Neck);rig.Update(mat);
            Point3D bent;Vector3D n;rig.Deform(p,new Vector3D(0,0,-1),.5,out bent,out n);
            Check(Math.Abs((bent-FeedingPose.Neck).Length-.26)<.0002&&Math.Abs(n.Length-1)<.0002,"72 derece baş dönüşünde ensenin orta halkası hacmini ve yüzey normalini koruyor");
        }
    }
}
