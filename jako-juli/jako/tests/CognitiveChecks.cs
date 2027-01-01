using System;
using System.IO;
using System.Linq;
using System.Windows.Media.Media3D;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void DailyChoices(string dir)
        {
            var viewport=new AviaryScene{Width=1040,Height=760};var canvas=new System.Windows.Size(1040,760);
            viewport.Measure(canvas);viewport.Arrange(new System.Windows.Rect(canvas));viewport.UpdateLayout();
            foreach(bool thirst in new[]{false,true}){
                var bird=Fresh();bird.Energy=thirst?128:20;bird.Water=thirst?8:27;bird.Fatigue=.14;
                bird.Duration=1;bird.Id="6ccea45c939c4423850e20543ead48b9";
                var action=thirst?Act.Iciyor:Act.Yiyor;
                for(int second=0;second<90&&bird.Action!=action;second++)Life.Advance(bird,1);
                if(bird.Action!=action)throw new Exception("Beslenme seçimi oluşmadı.");
                string folder=Path.Combine(dir,thirst?"drinking":"eating");Directory.CreateDirectory(folder);
                double station=AviaryGeometry.WorldX(Life.X(bird.Station));
                double x=AviaryGeometry.Mix(station,PerchFurniture.Contents(bird,thirst).X,.12);
                viewport.SetCamera(new System.Windows.Media.Media3D.Point3D(x,.66,.15),3.10,thirst?9:-9,14);
                for(int i=0;i<80;i++){
                    viewport.Pose(bird);Snap(viewport,Path.Combine(folder,i.ToString("D3")+".png"));
                    Life.Advance(bird,.04);
                }
            }
        }
        static void SocialApproach()
        {
            var bird=Fresh();var owner=new Person{Owner=true,Trust=.69};bird.People.Add(owner);
            bird.Energy=140;bird.Water=28;bird.Fatigue=.08;bird.ExploreNeed=.10;bird.Social=.92;bird.Stress=.10;
            bird.Station=bird.Target=Place.Yemlik;
            Life.ObservePerson(bird,true,owner);
            for(int i=0;i<80&&bird.Station!=Place.Bulusma;i++)Life.Advance(bird,1);
            Check(bird.Station==Place.Bulusma&&bird.Action==Act.Izliyor&&bird.ScreenEncounters==0,
                "Sosyal ihtiyaç yüksekken tanıdığı kişiyi görünce kendi seçimiyle buluşma yerine geliyor");
            double social=bird.Social;Life.Advance(bird,2);
            Check(bird.Social<social,"Gerçekten görünür kişiyle birlikte geçirilen süre sosyal ihtiyacı etkiliyor");
            var seeds=new Random(727);int hydrated=0,thirsty=0;
            for(int i=0;i<96;i++){
                int seed=seeds.Next();
                foreach(bool dry in new[]{false,true}){
                    var b=Fresh();b.Seed=seed;b.Energy=130;b.Water=dry?3:27;b.Social=.9;b.Fatigue=.08;
                    Life.ObservePerson(b,true,owner);
                    if(b.Target==Place.Suluk&&b.Mind.Intention==Intent.Drink){
                        if(dry)thirsty++;else hydrated++;
                    }
                }
            }
            Check(thirsty>hydrated+32,"Aynı tanıdık yüz geldiğinde susuzluk, suya yönelen motor yanıtını artırıyor");
        }
        static void MonthAtHome()
        {
            double min=900,max=0;
            for(int i=1;i<=4;i++){
                var bird=Fresh();bird.Seed=97+i*317;bird.Id=new Guid(i,0,0,new byte[8]).ToString("N");bird.DayOffset=8*3600;
                for(int day=0;day<30;day++)Life.AdvanceAway(bird,86400);
                min=Math.Min(min,bird.Reserve);max=Math.Max(max,bird.Reserve);
                if(bird.Time!=30*86400||bird.Eaten<=0||bird.Drunk<=0||bird.Hunger>.8||bird.Thirst>.8||
                    bird.ScreenEncounters!=0||bird.Sounds.Count!=0||bird.People.Count!=0)throw new Exception("30 günlük süreklilik");
            }
            Console.WriteLine("    Dört bireyde otuz gün sonunda enerji deposu: "+min.ToString("F0")+" – "+max.ToString("F0")+" kJ");
            Check(min>120&&max<850,"Dört ayrı birey 30 gün kendiliğinden beslenirken enerji deposu tükenmiyor veya kapasiteye dayanmıyor");
            var full=Fresh();full.Reserve=900;full.Energy=200;full.Action=Act.Bakiniyor;
            double before=full.Energy+full.Reserve;Life.Advance(full,1);
            Check(Near(before-full.Reserve-full.Energy,.0034*(1+.08*full.Molt)),
                "Depo doluyken yiyecek ve su girişi olmayan adımda yalnızca gerçek metabolik gider düşülüyor");
        }
        static void Planning()
        {
            var a=Fresh();var b=Fresh();
            foreach(var bird in new[]{a,b})for(int j=0;j<90;j++){
                bool play=j%2==0;bird.Energy=140;bird.Water=28;bird.Fatigue=.08;bird.Social=.05;
                bird.ExploreNeed=.9;bird.Stress=.7;bird.Mind.Decide(bird);
                bird.Mind.Intention=play?Intent.Play:Intent.Preen;
                if(play)bird.ExploreNeed-=.30;else bird.Stress-=.28;
                bird.Time+=play==(bird==a)?4:60;bird.Mind.Learn(bird);
            }
            Check(Near(a.Mind.BoutSeconds[(int)Intent.Play],4)&&Near(b.Mind.BoutSeconds[(int)Intent.Play],60)
                &&Near(a.Mind.Effects[(int)Intent.Play*8+6],b.Mind.Effects[(int)Intent.Play*8+6]),
                "Aynı eylem sonucunu ve eylemin öğrenilen süresini ayrı ayrı hatırlıyor");
            int quick=0,slow=0;var seeds=new Random(731);
            for(int j=0;j<128;j++){int seed=seeds.Next();foreach(var bird in new[]{a,b}){
                bird.Time=6000;bird.Seed=seed;bird.ExploreNeed=.9;bird.Stress=.7;bird.Mind.Intention=Intent.Look;
                bird.Mind.Recurrent=new double[8];var selected=bird.Mind.Decide(bird);
                if(selected==Intent.Play){if(bird==a)quick++;else slow++;}
            }}
            Console.WriteLine("    Kısa / uzun gecikmeden sonra aynı oyun sonucu, seçim sayıları "+quick+" / "+slow);
            Check(quick>slow+45,"Aynı sonucu daha kısa gecikmeyle alan bireyde oyun yolu daha sık ateşleniyor");
        }
        static void FullMemory(byte[] familiar,byte[] novel)
        {
            var bird=Fresh();bird.Time=3600;
            var person=new Person{Owner=true};bird.People.Add(person);
            Life.ObservePerson(bird,true,person);bird.Action=Act.Bakiniyor;
            for(int i=1;i<=64;i++){
                var known=new Motif{Number=i,Heard=i==2?1:18,Sessions=2,Last=10,Template=familiar};
                bird.Sounds.Add(known);
            }
            person.SoundLinks.Add(new SoundLink{Number=1,Strength=.8,Updated=3500});
            var pending=Acoustics.Hear(bird,novel,"uzun");
            Check(pending.Number==0&&bird.Sounds.Count==64&&person.SoundLinks.Count==1,"Dolu hafızada tek yeni duyum eski bir sesi silmiyor");
            bird.Time+=8;Acoustics.Hear(bird,novel,"uzun");bird.Time+=8;var learnt=Acoustics.Hear(bird,novel,"uzun");
            Check(learnt.Number==65&&learnt.Heard==3&&bird.Sounds.Count==64&&bird.Sounds.All(m=>m.Number!=2)
                &&bird.Sounds.Any(m=>m.Number==1)&&person.SoundLinks.Any(l=>l.Number==65),
                "Dolu hafızada tekrarlanan yeni ses yer buluyor, yerleşmiş sosyal ses korunuyor");
        }
        static void LoadedBendChecks()
        {
            double longest=0,slip=0,seam=0;
            int paths=0,strokes=0,launches=0;
            foreach(bool drink in new[]{false,true})foreach(int hz in new[]{24,60,144})
            foreach(int onset in new[]{37,200,1193})foreach(int seconds in new[]{1,2,4,7}){
                var b=Fresh();var m=new BirdMotion();var motor=new CervicalMotor();var gaze=new GazeMotion();
                var travel=b.Mind.Travel;int seed=b.Seed;var decision=b.Mind.Intention;
                b.Station=b.Target=drink?Place.Suluk:Place.Yemlik;
                b.WaterBowl=1+5*seconds;b.Bowl[0]=1+4*seconds;
                b.Action=Act.Bakiniyor;b.Duration=0;b.Time=onset;
                m.Sample(b,onset,!drink);
                var initial=FeedingPose.BodyTransform(m);
                var palms=new[]{m.Feet[0].Palm,m.Feet[1].Palm};
                b.Action=drink?Act.Iciyor:Act.Yiyor;
                m.Sample(b,onset,!drink);
                var start=FeedingPose.BodyTransform(m);
                foreach(var point in new[]{FeedingPose.Neck,FootPose.Hip(0),FootPose.Hip(1)})
                    seam=Math.Max(seam,(start.Transform(point)-initial.Transform(point)).Length);
                // Use the ordinary sustained meal with no preset end. Keep
                // the motor angles and velocities when the support changes.
                for(int i=0;i<=(seconds+1)*hz;i++){
                    if(i==seconds*hz){
                        b.Action=Act.Ucuyor;b.Target=Place.Tunek;
                        b.Duration=FlightMotor.ResidentSeconds(Math.Abs(Life.X(b.Target)-Life.X(b.Station)));
                        travel.Motor.Launch(b);
                    }
                    double age=i/(double)hz;
                    if(age>seconds+FlightPath.Push*b.Duration)break;
                    b.Time=onset+i/hz;b.Elapsed=i/hz-(i>=seconds*hz?seconds:0);b.Fraction=age-i/hz;
                    bool flying=b.Action==Act.Ucuyor;
                    double now=b.ObservationTime;
                    m.Sample(b,now,flying?drink:!drink,0,motor);
                    if(!flying)motor.Body(m,now);
                    b.Room.PlaceFeet(m,.94);gaze.Update(b,m,now);motor.Head(m,b);m.FitRelease();
                    var body=FeedingPose.BodyTransform(m);
                    if(m.Dip==1)strokes++;
                    if(flying)launches++;
                    for(int f=0;f<2;f++){
                        var foot=m.Feet[f];
                        longest=Math.Max(longest,(body.Transform(FootPose.Hip(f))-foot.Palm).Length);
                        slip=Math.Max(slip,(foot.Palm-palms[f]).Length);
                        if(foot.Load>0&&(foot.Lift!=0||foot.ReleaseShift.LengthSquared!=0))
                            throw new Exception("Yük taşıyan ayak yerinden oynadı");
                    }
                }
                if(b.Seed!=seed||b.Mind.Intention!=decision||b.Target!=Place.Tunek||b.Action!=Act.Ucuyor||
                    travel.Motor.Landings!=0||b.Eaten!=0||b.Drunk!=0)
                    throw new Exception("Duruş örneklemesi hedefi, öğrenmeyi veya tüketimi değiştirdi");
                paths++;
            }
            Check(paths==72&&seam<1e-10,"Yem ve suya eğilmenin ilk anında boyun kökü ve kalçalar yer değiştirmiyor");
            Check(strokes>0&&launches>0&&longest<=2*FootPose.LegLink+1e-9&&slip<1e-9,
                "72 kap ve kalkış geçişinde tabanlar dalda sabit kalıyor ve iki bacak da erişim içinde");
        }
        static void FeedingContact()
        {
            BillSenseChecks();
            LoadedBendChecks();
            LiquidContactChecks();
            GrainApproachChecks();
            foreach(bool drinking in new[]{false,true})foreach(double amount in new[]{1.0,20.0,39.0}){
                var bird=Fresh();bird.Action=drinking?Act.Iciyor:Act.Yiyor;bird.Station=bird.Target=drinking?Place.Suluk:Place.Yemlik;
                bird.Duration=10;bird.WaterBowl=amount;bird.Bowl[0]=amount;
                var m=new BirdMotion();var gaze=new GazeMotion();bool touched=false,headUp=false;
                double maxHeightError=0,maxRadius=0;
                for(int i=1;i<200;i++){
                    double t=i/40.0;bird.Elapsed=(int)t;bird.Fraction=t-bird.Elapsed;bird.Time=200+bird.Elapsed;
                    bird.PersonSeen=true;bird.FaceX=-.6;bird.FaceY=.3;
                    m.Sample(bird,200+t,!drinking);gaze.Update(bird,m,200+t);
                    var tip=FeedingPose.Tip(m);var target=PerchFurniture.Contents(bird,drinking);
                    if(m.Dip>.9999){
                        maxHeightError=Math.Max(maxHeightError,Math.Abs(tip.Y-target.Y));
                        double r=Math.Sqrt(Math.Pow(tip.X-target.X,2)+Math.Pow(tip.Z-target.Z,2));maxRadius=Math.Max(maxRadius,r);
                        touched=true;
                    }else if(m.Dip<.02&&tip.Y>target.Y+.35)headUp=true;
                }
                Check(touched&&headUp&&maxHeightError<.003&&maxRadius<.152,
                    (drinking?"Su":"Yem")+" düzeyi "+amount+" iken gaga iç yüzeye değip tekrar kalkıyor ("+maxRadius.ToString("F3")+")");
            }
        }
        static void GrainApproachChecks(){
            int paths=0;
            foreach(int onset in new[]{37,200,1193})foreach(int hz in new[]{25,60,120,240}){
                var b=Fresh();b.Action=Act.Yiyor;b.Station=b.Target=Place.Yemlik;b.Duration=18;
                var m=new BirdMotion();var prior=new Point3D();
                double heading=0,previousDip=-1;int pickup=-1;
                for(int i=0;i<15*hz;i++){
                    double age=i/(double)hz;b.Elapsed=(int)age;b.Time=onset+b.Elapsed;b.Fraction=age-b.Elapsed;
                    m.Sample(b,onset+age,true);var tip=FeedingPose.Tip(m);
                    if(age>=1&&m.Dip==0&&previousDip==0&&
                        (Math.Abs(m.Yaw-heading)*hz>8||(tip-prior).Length*hz>.6))
                        throw new Exception("Gaga yemlerin üzerinde kareler arasında sıçradı");
                    if(m.Dip==1){
                        if(previousDip!=1)pickup++;
                        var site=PerchFurniture.Contents(b,false)+new Vector3D(.038*Math.Sin((onset+pickup)*2.36),0,.028*Math.Sin((onset+pickup)*1.72));
                        if((tip-site).Length>1e-8)throw new Exception("Temas sırasında gaga yemden kaydı");
                    }
                    prior=tip;heading=m.Yaw;previousDip=m.Dip;
                }
                if(pickup<3)throw new Exception("Yemlikte yeterli sayıda temas gözlenmedi");
                paths++;
            }
            Check(paths==12,"Üç başlangıç ve dört kare hızında gaga her yem noktasında sabit, havadaki iki nokta arasında sürekli");
        }
        static void LiquidContactChecks(){
            LiquidCrossingChecks();
            LiquidMeshContact();
            PlacedFurnitureChecks();
            int paths=0;
            foreach(double amount in new[]{1.0,20,39})foreach(int side in new[]{-1,1}){
                var b=Fresh();var scene=new PerchFurniture();var pose=new BirdMotion();
                b.WaterBowl=amount;b.Time=300;
                var surface=scene.Root.Children.OfType<Model3DGroup>().SelectMany(g=>g.Children.OfType<GeometryModel3D>())
                    .Select(g=>g.Geometry as MeshGeometry3D).Single(m=>m!=null&&m.Positions.Count==15*57);
                var calm=surface.Positions.ToArray();var centre=PerchFurniture.Contents(b,true);
                Func<bool> rippled=()=>surface.Positions.Where((p,i)=>Math.Abs(p.Y-calm[i].Y)>.001).Any();
                Action<double,double> place=(dx,dy)=>{
                    var move=centre+new Vector3D(side*dx,dy,0)-FeedingPose.Tip(pose);
                    scene.Update(b,pose,new TranslateTransform3D(move.X,move.Y,move.Z));
                };
                b.Action=Act.Iciyor;pose.Dip=1;
                place(0,.01);bool dry=!rippled();
                place(.4,-.002);dry&=!rippled();
                place(0,-.5);dry&=!rippled();
                // Below the sloping steel, also inside the surface footprint.
                place(.17,PerchFurniture.Bottom+.028*PerchFurniture.Depth-centre.Y);dry&=!rippled();
                b.Action=Act.Bakiniyor;pose.Dip=0;place(.07,-.002);
                bool touched=rippled();
                b.Time+=2;place(.07,-.002);bool settled=!rippled();
                place(.07,.01);place(.07,-.002);bool renewed=rippled();
                b.WaterBowl=0;place(.07,-.002);b.WaterBowl=amount;place(.07,.01);
                if(!dry||!touched||!settled||!renewed||rippled()||b.Action!=Act.Bakiniyor||b.WaterBowl!=amount)
                    throw new Exception("Gaga, su ve çelik yüzeyleri ayrılmadı · "+amount+" / "+side);
                paths++;
            }
            Check(paths==6,"Üç dolulukta iki yönden yalnız suya giren gaga dalga üretiyor, sürekli temas ve boş kap yeni dalga üretmiyor");
        }
        static void LiquidMeshContact(){
            int measured=0,outside=0;
            foreach(double amount in new[]{5.0,33}){
                var b=Fresh();var scene=new PerchFurniture();var pose=new BirdMotion();
                b.WaterBowl=amount;b.Time=200;scene.Update(b,pose);
                var group=scene.Root.Children.OfType<Model3DGroup>().Single(g=>g.Children.OfType<GeometryModel3D>()
                    .Any(m=>((MeshGeometry3D)m.Geometry).Positions.Count==15*57));
                var mesh=(MeshGeometry3D)group.Children.OfType<GeometryModel3D>().Single(m=>((MeshGeometry3D)m.Geometry).Positions.Count==15*57).Geometry;
                var calm=mesh.Positions.ToArray();
                Action<Point3D> place=p=>{
                    var delta=group.Transform.Transform(p)-FeedingPose.Tip(pose);
                    scene.Update(b,pose,new TranslateTransform3D(delta.X,delta.Y,delta.Z));
                };
                Func<bool> wet=()=>mesh.Positions.Where((p,i)=>Math.Abs(p.Y-calm[i].Y)>.0005).Any();
                foreach(int sector in new[]{0,6,14,24,34,41,53}){
                    foreach(int ring in new[]{12,13})foreach(double mix in new[]{.16,.44,.77}){
                        var a=calm[ring*57+sector];var b0=calm[(ring+1)*57+sector];var b1=calm[(ring+1)*57+sector+1];
                        // This point is inside a rendered triangle, not on a ring or radial edge.
                        var surface=a+((b0-a)*.35+(b1-a)*.65)*mix;
                        var above=surface+new Vector3D(0,.00001,0);var below=surface-new Vector3D(0,.00001,0);
                        b.Time+=2;b.Fraction=0;place(above);
                        if(wet())throw new Exception("Gaga çizilen su yüzeyinin üstündeyken dalga başladı · "+ring+"/"+mix);
                        b.Fraction=.03125;place(below);
                        if(!wet())throw new Exception("Gaga su üçgenini geçince temas kayboldu · "+ring+"/"+mix);
                        measured++;
                    }
                    var edge=calm[14*57+sector]+.5*(calm[14*57+sector+1]-calm[14*57+sector]);
                    var radial=new Vector3D(edge.X-PerchFurniture.WaterX,0,edge.Z-PerchFurniture.DishZ);radial.Normalize();
                    var beyond=edge+.00010*radial;
                    b.Time+=2;b.Fraction=0;place(beyond+new Vector3D(0,.012,0));
                    b.Fraction=.03125;place(beyond-new Vector3D(0,.0001,0));
                    if(wet())throw new Exception("Su çokgeninin dışındaki gaga dalga üretti");
                    outside++;
                }
            }
            Check(measured==84&&outside==14,"84 gaga geçişinde temas çizilen su üçgeninde başladı, dış kenarın ötesindeki 14 geçiş suya değmedi");
        }
        static void LiquidCrossingChecks(){
            int paths=0;
            foreach(double amount in new[]{10.0,37})foreach(string route in new[]{"orta","kenar","dışarıdan"})
            foreach(int direction in new[]{-1,1}){
                Point3D[] reference=null;
                foreach(int frames in new[]{1,4,8})foreach(bool queued in new[]{false,true}){
                    var scene=new PerchFurniture();var pose=new BirdMotion();var bird=Fresh();
                    bird.WaterBowl=amount;bird.Time=199;scene.Update(bird,pose);
                    var liquid=scene.Root.Children.OfType<Model3DGroup>().Single(g=>g.Children.OfType<GeometryModel3D>()
                        .Any(m=>((MeshGeometry3D)m.Geometry).Positions.Count==15*57));
                    var mesh=(MeshGeometry3D)liquid.Children.OfType<GeometryModel3D>().Single(m=>((MeshGeometry3D)m.Geometry).Positions.Count==15*57).Geometry;
                    var calm=mesh.Positions.ToArray();
                    for(int i=0;i<=frames;i++){
                        double t=i/(double)frames;
                        double radial=route=="dışarıdan"?.239-.061*t:(route=="kenar"?.185:.038)+.019*t;
                        double height=route=="dışarıdan"?.15-.165*t:.008-.018*t;
                        var path=new Point3D(PerchFurniture.WaterX+direction*radial,height,PerchFurniture.DishZ+.001*t);
                        var delta=liquid.Transform.Transform(path)-FeedingPose.Tip(pose);
                        At(bird,200-.04*(1-t));if(queued&&i==frames)bird.Fraction=7.25;
                        var offset=new TranslateTransform3D(delta.X,delta.Y,delta.Z);scene.Update(bird,pose,offset);
                        if(i==frames){At(bird,200.125);scene.Update(bird,pose,offset);}
                    }
                    var points=mesh.Positions.ToArray();
                    if(!points.Where((p,i)=>Math.Abs(p.Y-calm[i].Y)>.001).Any()||
                        reference!=null&&points.Where((p,i)=>Math.Abs(p.Y-reference[i].Y)>1e-8).Any())
                        throw new Exception("Gaga suya girerken dalga çizim sıklığıyla değişti: "+route+" / "+frames);
                    reference=points;
                }
                paths++;
            }
            Check(paths==12,"On iki eğik su girişinde dalganın konumu ve yaşı ara kare sayısından ve bekleyen yaşam süresinden bağımsız");
        }
        static void CompetingSounds(byte[] familiarCode,byte[] newCode)
        {
            double[] distractor=new double[2];
            for(int group=0;group<2;group++){
                var b=Fresh();Motif first=null,second=null;
                for(int trial=0;trial<20;trial++){
                    b.Time+=45;first=Acoustics.Hear(b,familiarCode,"oda");
                    b.Time+=3;
                    if(group==0){b.WaterBowl=12;Life.FillWater(b);}
                    else{b.Time+=25;b.Attention.Tick(b);}
                }
                for(int trial=0;trial<16;trial++){
                    b.Time+=45;first=Acoustics.Hear(b,familiarCode,"oda");
                    b.Time+=2;second=Acoustics.Hear(b,newCode,"oda");
                    if(group==0&&trial==0)Check(first!=second&&b.Attention.ExpectedBowl(b.Time)==Place.Suluk,
                        "Araya yeni bir ses girince tanıdık su ipucu çalışma belleğinde kalıyor");
                    b.Time+=2;b.WaterBowl=12;Life.FillWater(b);
                }
                distractor[group]=second.WaterExpectation;
                if(group==0){
                    double before=first.WaterExpectation;
                    b.Time+=30;Acoustics.Hear(b,familiarCode,"oda");b.Time+=2;Acoustics.Hear(b,newCode,"oda");
                    b.Action=Act.Uyuyor;b.Time++;b.Attention.Tick(b);
                    Check(!b.Attention.ExpectedBowl(b.Time).HasValue&&Near(before,first.WaterExpectation)&&Near(distractor[0],second.WaterExpectation),
                        "Uykuya geçerken iki sesin de bekleyen izi öğrenilmiş bağı değiştirmeden kapanıyor");
                }
            }
            Console.WriteLine("    Araya giren sesin su beklentisi, önceki ipucu güvenilir / ilişkisiz: {0:F3} / {1:F3}",distractor[0],distractor[1]);
            Check(distractor[0]<.10&&distractor[1]>.40&&distractor[1]-distractor[0]>.35,
                "Aynı son sesi duyduğunda suyu hangi ipucuyla ilişkilendireceğini önceki deneyim belirliyor");
        }
        static void Cognition(string dir)
        {
            SignalsAndChoices(Path.Combine(dir,"sinyal"));FeedingContact();Planning();SocialApproach();MonthAtHome();
            var bird=Fresh();var code=Acoustics.Encode(Tone(178));
            var other=(byte[])code.Clone();
            for(int i=0;i<other.Length;i++)if(i%Acoustics.Stride>=2)other[i]=(byte)(255-other[i]);
            CompetingSounds(code,other);
            FullMemory(code,other);
            var first=Acoustics.Hear(bird,code,"a");double novel=bird.Attention.Alert(bird.Time);
            for(int i=0;i<8;i++){bird.Time++;Acoustics.Hear(bird,code,"a");}
            double familiar=bird.Attention.Alert(bird.Time);
            bird.Time++;var second=Acoustics.Hear(bird,other,"a");
            Check(second!=first&&novel>.95&&familiar<.31&&bird.Attention.Alert(bird.Time)>.95,"Tekrarlanan sese alışıyor, farklı ses yeniden dikkat çekiyor");
            bird.Time+=650;Acoustics.Hear(bird,code,"a");
            Check(bird.Attention.Alert(bird.Time)>.96,"Ara verildikten sonra sese yönelme geri geliyor");

            var owner=new Person{Owner=true};var guest=new Person();
            bird.People.Add(owner);bird.People.Add(guest);
            for(int i=0;i<12;i++){
                bird.Time+=60;Life.ObservePerson(bird,true,owner);bird.Action=Act.Bakiniyor;
                Acoustics.Hear(bird,code,"ev");
                bird.Time+=60;Life.ObservePerson(bird,true,guest);bird.Action=Act.Bakiniyor;
                Acoustics.Hear(bird,other,"ev");
            }
            int ownerChoice=0,guestChoice=0;var seeds=new Random(332);
            for(int i=0;i<256;i++){
                int seed=seeds.Next();
                foreach(var partner in bird.People){
                    Life.ObservePerson(bird,true,partner);bird.Seed=seed;first.LastAttempt=second.LastAttempt=-1000;
                    if(Acoustics.Rehearse(bird)==first){if(partner==owner)ownerChoice++;else guestChoice++;}
                }
            }
            Console.WriteLine("    Aynı 256 seçimde birinci sesi taklit: "+ownerChoice+" / "+guestChoice);
            Check(ownerChoice>guestChoice+100&&owner.SoundLinks.Count==1&&guest.SoundLinks.Count==1,"Tanıdığı iki kişiyle ayrı sesler öğreniyor ve aynı koşullarda farklı sesler seçiyor");
            Life.ObservePerson(bird,true,null);
            Check(SocialLearning.Affinity(bird,first.Number)==0&&bird.VisiblePerson==null,"Kimlik belirsizken kişiye özel ses bağı kullanılmıyor");

            var exchange=new CallObservation();var clock=DateTime.UtcNow;
            for(int i=0;i<12;i++){
                exchange.Start(owner,clock);exchange.Update(owner,clock.AddSeconds(3),true);
                exchange.Start(guest,clock);exchange.Update(guest,clock.AddSeconds(9),false);
            }
            double old=guest.Opportunities;exchange.Start(guest,clock);exchange.Update(owner,clock.AddSeconds(2),true);
            Check(owner.ResponseBias()>.25&&guest.ResponseBias()<-.25&&guest.Opportunities==old,"Karşılıklı sesleşme ve yanıtsız çağrılar ayrı öğreniliyor, kişi değişince deneme bırakılıyor");
            int callsWhenAnswered=0,callsWhenSilent=0,both=0;
            for(int i=0;i<128;i++){
                int seed=seeds.Next();bool answered=false;
                foreach(var history in new[]{owner,guest}){
                    var subject=Fresh();subject.DayOffset=12*3600;subject.Duration=1;subject.Seed=seed;
                    subject.Water=28;subject.Energy=135;subject.Fatigue=.18;subject.ExploreNeed=.12;subject.Stress=.10;subject.Social=.55;
                    var person=new Person{Trust=0,Opportunities=history.Opportunities,Answers=history.Answers};
                    Life.ObservePerson(subject,true,person);Life.Advance(subject,1);
                    bool called=subject.Mind.Waking.Motors.Fired==(int)Intent.Call;
                    if(history==owner){answered=called;if(called)callsWhenAnswered++;}
                    else if(called){callsWhenSilent++;if(answered)both++;}
                }
            }
            // Exact one-sided sign test on pairs with different outcomes.
            int discordant=callsWhenAnswered+callsWhenSilent-2*both;
            double term=Math.Pow(.5,discordant),tail=term;
            for(int k=0;k<callsWhenSilent-both;k++){term*=((double)discordant-k)/(k+1);tail+=term;}
            Console.WriteLine("    Eşlenmiş 128 seçimde seslenme "+callsWhenAnswered+" / "+callsWhenSilent+", p="+tail.ToString("G3"));
            Check(callsWhenAnswered>callsWhenSilent&&tail<.01,"Yalnız görülen kişinin yanıt geçmişi değiştirilince seslenme daha sık başlıyor");

            var learner=Fresh();learner.Action=Act.Bakiniyor;var signal=Acoustics.Hear(learner,code,"ev");
            Check(!learner.Attention.ExpectedBowl(learner.Time).HasValue,"Yeni bir sesin doğuştan yem veya su anlamı yok");
            for(int i=0;i<9;i++){
                learner.Time+=60;learner.Action=Act.Bakiniyor;Acoustics.Hear(learner,code,"ev");
                learner.Time+=3;learner.Bowl[0]=10;Life.Fill(learner,Food.Pelet);
            }
            learner.Time+=45;Acoustics.Hear(learner,code,"ev");
            Check(learner.Attention.ExpectedBowl(learner.Time)==Place.Yemlik&&signal.FoodExpectation>.70,"Sesin ardından gerçekten yem eklenince sonraki sefer yemliği öngörüyor");
            var model=new BirdMotion();var gaze=new GazeMotion();model.Sample(learner,learner.Time,false);double baseTurn=model.HeadTurn;
            gaze.Update(learner,model,learner.Time);
            Check(model.HeadTurn<baseTurn-12,"Öğrenilen yem beklentisi çizilen başı yemlik yönüne çeviriyor");
            for(int i=0;i<14;i++){
                learner.Time+=60;learner.Attention.Tick(learner);Acoustics.Hear(learner,code,"ev");
            }
            Check(!learner.Attention.ExpectedBowl(learner.Time).HasValue&&signal.FoodExpectation<.16,"Beklenen sonuç tekrarlanmayınca ilişkinin etkisi sönüyor");
            for(int i=0;i<12;i++){
                learner.Time+=45;Acoustics.Hear(learner,code,"ev");learner.Time+=3;
                learner.WaterBowl=20;Life.FillWater(learner);
            }
            learner.Time+=45;Acoustics.Hear(learner,code,"ev");
            Check(learner.Attention.ExpectedBowl(learner.Time)==Place.Suluk&&signal.WaterExpectation>.75,"Aynı ses artık sudan önce gelince beklenti suluk yönüne değişiyor");
            double expected=signal.WaterExpectation;
            Life.AdvanceAway(learner,300);
            Check(!learner.Attention.ExpectedBowl(learner.Time).HasValue&&signal.WaterExpectation==expected,"Kapalı geçen sürede gözlenmemiş sonuçtan eğitim yapılmıyor");
            learner.Action=Act.Bakiniyor;Acoustics.Hear(learner,code,"ev");learner.Action=Act.Uyuyor;learner.WaterBowl=10;Life.FillWater(learner);
            Check(signal.WaterExpectation==expected&&!learner.Attention.ExpectedBowl(learner.Time).HasValue,"Uykuya geçince açık beklenti kapanıyor");

            learner.Action=Act.Bakiniyor;learner.ScreenLeft=true;learner.Attention.LocateScreen(-.82,.47);
            Life.ObserveBird(learner,true);Life.ObserveBird(learner,false);double lost=learner.Time;
            Check(!learner.HasCompanion&&learner.Attention.Search(learner,lost)>.9&&learner.Attention.ScreenX<-.8
                &&learner.Attention.ScreenY>.4&&learner.Attention.Search(learner,lost+15)==0,"Kaybolan kuşun son konumu kısa süre aranıyor, yeni bir karşılaşma sayılmıyor");
            var store=new Store(dir);store.Save(bird);var same=Store.Read(store.FileName);
            Check(Near(bird.Traits.Retention,same.Traits.Retention)&&Near(bird.Traits.LearningRate,same.Traits.LearningRate)
                &&!Near(bird.Traits.Retention,new Aptitudes("beb4574203074092963a3868a21d4eee").Retention),"Öğrenme ve hatırlama eğilimi bireye özgü ve yeniden açılışta kararlı");
            Check(same.People[0].SoundLinks.Count==1&&Near(owner.Answers,same.People[0].Answers)
                &&same.VisiblePerson==null&&same.Attention.Alert(same.Time)<.001,"Öğrenilen sosyal geçmiş kayda geçiyor, anlık gözlem geri yüklenmiyor");
            var legacy=XElement.Load(store.FileName);
            foreach(var name in new[]{"SoundLinks","Answers","Opportunities","FoodExpectation","WaterExpectation","Habituation","BoutSeconds"})
                foreach(var field in legacy.Descendants(name).ToList())field.Remove();
            string legacyFile=Path.Combine(dir,"previous.xml");legacy.Save(legacyFile);
            var upgraded=Store.Read(legacyFile);
            Check(upgraded.Id==bird.Id&&upgraded.Sounds.Count==2&&upgraded.People.Count==2
                &&upgraded.People.All(p=>p.SoundLinks.Count==0),"Eski biçimdeki yüz ve ses hafızası yeni öğrenme alanlarıyla açılıyor");
            store.Save(learner);var retained=Store.Read(store.FileName);
            Check(Near(retained.Sounds[0].WaterExpectation,expected),"Sese bağlı öğrenilmiş su beklentisi kayıttan geri geliyor");
        }
    }
}
