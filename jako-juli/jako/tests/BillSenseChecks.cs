using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;

namespace Tunek
{
    sealed partial class PerchFurniture
    {
        // Independent vertical-ray reference in the transformed world space.
        // Look up the last intersection on a downward path, including any
        // lower faces of a discrete piece. Never call the production sweep.
        internal double VerticalReference(Point3D top,Point3D bottom){
            double last=0;
            foreach(var part in food.Children){
                var piece=part==bed?(GeometryModel3D)bed.Children[0]:(GeometryModel3D)part;
                var mesh=(MeshGeometry3D)piece.Geometry;
                var pose=piece.Transform.Value;
                if(part==bed)pose.Append(bedSize.Value);
                pose.Append(foodLevel.Value);
                var tri=mesh.TriangleIndices;
                for(int k=0;k<tri.Count;k+=3){
                    var a=pose.Transform(mesh.Positions[tri[k]]);
                    var u=pose.Transform(mesh.Positions[tri[k+1]])-a;
                    var v=pose.Transform(mesh.Positions[tri[k+2]])-a;
                    var w=top-a;
                    double det=u.X*v.Z-v.X*u.Z;
                    if(Math.Abs(det)<1e-16)continue;
                    double x=(w.X*v.Z-w.Z*v.X)/det,y=(w.Z*u.X-w.X*u.Z)/det;
                    if(x<0||y<0||x+y>1)continue;
                    double t=(a.Y+x*u.Y+y*v.Y-top.Y)/(bottom.Y-top.Y);
                    if(t>last&&t<=1)last=t;
                }
            }
            return last;
        }
    }

    public static partial class Checks
    {
        // Prescribed local geometry only. Never advance life, consume food,
        // select a meal or send an observation to an application window.
        static double[][] BillSweepRows(){return BillSweeps(null);}
        static double[][] BillClearanceRows(){
            var samples=new List<double[]>();
            BillSweeps(samples);return samples.ToArray();
        }
        static double[][] BillSweeps(List<double[]> samples){
            var rows=new List<double[]>();
            var home=new PerchFurniture();
            var model=new Plumage();
            foreach(int type in new[]{0,1,2,3})
            foreach(double amount in new[]{1.0,20,39})
            foreach(int hz in new[]{25,50,100}){
                int dips=0,crossed=0,mask=0,patchMask=0,verified=0;
                int minLead=int.MaxValue,maxLead=0;
                foreach(int onset in new[]{37,200,1193}){
                    var b=Fresh();b.Action=Act.Yiyor;b.Station=b.Target=Place.Yemlik;b.Duration=18;
                    b.Bowl=new double[4];b.Bowl[type]=amount;b.Meal=(Food)type;
                    var motion=new BirdMotion();var sense=b.Attention.Bill;
                    home.Update(b,motion);
                    bool measuring=false;
                    int first=-1;
                    double entry=0,peak=0;
                    for(int i=0;i<15*hz;i++){
                        double age=i/(double)hz;
                        b.Elapsed=(int)age;b.Time=onset+b.Elapsed;b.Fraction=age-b.Elapsed;
                        motion.Sample(b,onset+age,true);
                        if(motion.Dip==0){sense.Clear();measuring=true;first=-1;}
                        if(!measuring)continue;
                        model.PoseJaw(motion.Gape);
                        var pose=FeedingPose.HeadTransform(motion);pose.Append(FeedingPose.BodyTransform(motion));
                        double? clearance=null;
                        bool overlap=samples==null?home.BillOverlap(model.Bill,pose):home.SampleBill(model.Bill,pose,out clearance);
                        sense.Observe(onset+age,FeedingPose.Tip(motion),home,0,overlap,clearance);
                        if(sense.PatchNow==true&&first<0){
                            first=i;
                            if(samples!=null)entry=peak=clearance.Value;
                            if(!sense.PatchStartAfter.HasValue||!sense.PatchStartBy.HasValue||
                                !Near(sense.PatchStartAfter.Value,onset+(i-1)/(double)hz)||
                                !Near(sense.PatchStartBy.Value,onset+age))
                                throw new Exception("Bill onset interval");
                            if(hz==25&&home.PiercingReference(model.Bill,pose))verified++;
                        }
                        if(clearance.HasValue)peak=Math.Max(peak,clearance.Value);
                        if(motion.Dip==1){
                            if(samples!=null){
                                double distance=home.VerticalClearance(model.Bill,pose);
                                var plus=pose;plus.OffsetY+=distance+1e-7;
                                var minus=pose;minus.OffsetY+=distance-1e-7;
                                bool above=home.BillOverlap(model.Bill,plus);
                                bool below=home.BillOverlap(model.Bill,minus);
                                samples.Add(new[]{(double)type,amount,hz,onset,dips,first<0?-1:entry,distance,
                                    above?1:0,below?1:0,2*PerchFurniture.RimRadius,peak,sense.PeakClearance??-1});
                            }
                            if(first>=0){
                                minLead=Math.Min(minLead,i-first);
                                maxLead=Math.Max(maxLead,i-first);
                            }
                            if(sense.LastCrossing.HasValue){mask|=1<<dips;crossed++;}
                            if(sense.LastPatch.HasValue)patchMask|=1<<dips;
                            dips++;
                            measuring=false;
                        }
                    }
                    if(b.Bowl[type]!=amount||b.Eaten!=0)throw new Exception("Intake changed");
                }
                rows.Add(new[]{(double)type,amount,hz,dips,crossed,mask,patchMask,verified,minLead,maxLead});
            }
            return rows.ToArray();
        }
        static void BillTransferChecks(){
            var b=Fresh();var scene=new PerchFurniture();var motion=new BirdMotion();
            b.Bowl=new double[]{20,0,0,0};scene.Update(b,motion);
            var centre=new Point3D(PerchFurniture.FoodX+.0137,0,PerchFurniture.DishZ+.0181);
            var up=new Vector3D(0,.3,0);
            var signal=b.Attention.Bill;
            signal.Observe(1.91,centre+up,scene,0);
            signal.Observe(1.96,centre-up,scene,0);
            double hit=signal.LastCrossing.Value;
            b.Bowl[0]=19.8;scene.Update(b,motion);
            signal.Observe(2.01,centre+up,scene,.2);
            Check(!signal.Measured&&signal.TransferAt==2&&Near(signal.TransferLag.Value,2-hit)&&
                signal.LastCrossing==hit,"Yem azalırken yalnız önceki yüzeyde aktarım öncesinde ölçülen kesişme korunuyor");
            signal.Observe(2.03,centre+up,scene,.2);
            At(b,2.03);var utc=DateTime.UtcNow;
            var panel=CareReading.Read(b,utc,new CareSignals(),true,false,utc,0,false,false,utc,0);
            Check(panel.BillDetail.Contains("Kursağa son aktarım")&&panel.BillDetail.Contains("ms önce kesişme"),
                "Panel temas ve aktarım saatlerini ayrı tutuyor");
            for(int i=1;i<=20;i++)signal.Observe(2.01+i*.05,centre+up,scene,i==20?.4:.2);
            Check(signal.TransferAt==3&&!signal.TransferLag.HasValue&&signal.LastCrossing==hit,
                "Önceki saniyedeki kesişme sonraki kursak aktarımına kanıt sayılmıyor");
            signal.Observe(3.05,centre-up,scene,.4);
            Check(!signal.TransferLag.HasValue&&signal.LastCrossing>3,
                "Aktarım sonrasındaki kesişme geçmişe eklenmiyor");
            signal.Observe(4.01,centre+up,scene,.6);
            Check(!signal.TransferAt.HasValue&&!signal.LastCrossing.HasValue,
                "Eksik bir zaman aralığında besin sayacı değişince temas uydurulmuyor");
            var other=new PerchFurniture();other.Update(b,motion);
            signal.Observe(4.04,centre-up,other,.6);
            Check(!signal.Measured&&!signal.LastCrossing.HasValue,"İki farklı sahne arasında gaga yolu birleştirilmiyor");
        }

        static void BillSceneChecks(){
            var b=Fresh();b.Bowl=new double[]{0,20,0,0};b.Action=Act.Yiyor;
            b.Meal=Food.Sebze;b.Station=b.Target=Place.Yemlik;b.Duration=18;
            var scene=new AviaryScene();
            var sense=b.Attention.Bill;
            var seed=b.Seed;var intention=b.Mind.Intention;
            for(int i=0;i<250;i++){
                double age=i/25.0;
                b.Elapsed=(int)age;At(b,200+age);
                scene.Pose(b);scene.SenseFeathers(b);
            }
            var last=sense.LastCrossing;
            var at=DateTime.UtcNow;
            var readout=CareReading.Read(b,at,new CareSignals(),true,false,at,0,false,false,at,0);
            Check(readout.BillDetail.Contains("Gaga yüzey")&&readout.BillDetail.Contains("iki örnek arasında")&&
                readout.BillDetail.Contains("kap çapı")&&sense.PeakClearance>0,
                "Panelde gaga yüzeyinin gözlendiği zaman aralığı da görünüyor");
            var lift=sense.Lift;
            for(int i=0;i<5;i++)scene.SenseFeathers(b);
            Check(lift.Count>=2&&sense.Lift.Count==lift.Count&&lift.Expected==sense.Lift.Expected&&
                readout.BillDetail.Contains("Son gaga yükselişi")&&readout.BillDetail.Contains("ortalamasından farkı"),
                "Sahnedeki son gövde ve baş duruşu panelde, tekrar gözlem yükseliş belleğini değiştirmiyor");
            Check(sense.LastPatch.HasValue&&sense.PatchNow.HasValue,
                "Sahnedeki son gaga yüzeyi ayrı bir zaman işareti bırakıyor");
            Check(last.HasValue&&sense.LastCrossing==last&&sense.Current(b.ObservationTime)&&
                b.Eaten==0&&b.Bowl[1]==20&&b.Action==Act.Yiyor&&b.Target==Place.Yemlik&&
                b.Seed==seed&&b.Mind.Intention==intention,
                "Çizilmiş modelden okunan gaga izi tekrarlı okumada sabit, kursak ve kararlar değişmiyor");
            b.Time++;scene.SenseFeathers(b);
            Check(!sense.Measured&&!sense.LastCrossing.HasValue&&!sense.LastPatch.HasValue&&!sense.PatchNow.HasValue,"Bir önceki duruşun gagası yeni ölçüm sayılmıyor");
            var model=new Plumage();var m=new BirdMotion();
            m.Sample(b,b.ObservationTime,true);
            model.Pose(b,m,new Vector3D(0,0,1));
            var shift=new Vector3D(.085,-.037,.091);
            model.Root.Transform=new TranslateTransform3D(shift);
            var neck=new Vector3D(-.003,.009,.004);
            model.LoadNeck(neck,m);
            Check((model.SceneHook-(FeedingPose.Tip(m)+shift+neck)).Length<1e-10&&Near(model.Posture.Height,model.SceneHook.Y),
                "Son boyun düzeltmesi ve sahne kayması yemle aynı uzayda bir kez uygulanıyor");
        }
        static void BillSenseChecks(){
            BillPatchChecks();
            BillPieceChecks();
            MealWindowChecks();
            BillLiftChecks();
            BillTransferChecks();
            BillSceneChecks();
            var a=new Point3D();var b=new Point3D(2,0,0);var c=new Point3D(0,2,0);
            var p=new Point3D(.5,.5,1);var q=new Point3D(.5,.5,-1);var middle=p+(q-p)*.5;
            Check(BillSurface.Cross(a,b,c,p,q)==.5&&BillSurface.Cross(c,b,a,q,p)==.5&&
                BillSurface.Cross(a,b,c,p,middle)==1&&BillSurface.Cross(a,b,c,middle,q)==0&&
                BillSurface.Cross(a,b,c,a,b)==0&&BillSurface.Cross(a,a,c,p,q)==0,
                "Gaga izi iki yönde de kesişiyor, başlangıç ucu ve yüzey boyunca kayma sayılmıyor");
            var edge=new Point3D(1,1,1);var drop=new Vector3D(0,0,2);
            var step=new Vector3D(0,Math.Pow(2,-30),0);
            var tiny=new Vector3D(0,0,Math.Pow(2,-40));
            Check(BillSurface.Cross(a,b,c,edge,edge-drop)==.5&&
                BillSurface.Cross(a,b,c,edge+step,edge+step-drop)==0&&
                BillSurface.Cross(a,b,c,edge-step,edge-step-drop)==.5&&
                BillSurface.Cross(a,b,c,middle+tiny,middle-tiny)==.5&&
                BillSurface.Cross(a,b,c,p,middle+tiny)==0,
                "Kenar ve küçük aralıklar gaga ucuna yapay bir temas yarıçapı eklemiyor");
            var home=new PerchFurniture();var bird=Fresh();var motion=new BirdMotion();
            var centre=new Point3D(PerchFurniture.FoodX+.0137,0,PerchFurniture.DishZ+.0181);
            var up=new Vector3D(0,.3,0);
            int matched=0,miss=0,hit=0;
            foreach(double amount in new[]{1.0,20,39})foreach(int type in new[]{0,1,2,3}){
                bird.Bowl=new double[4];bird.Bowl[type]=amount;
                home.Update(bird,motion);
                foreach(double x in new[]{0.0,.0673,.1457,.2531}){
                    var path=centre+new Vector3D(x,0,0);
                    double expected=home.VerticalReference(path+up,path-up);
                    double found=home.FoodCrossing(path+up,path-up);
                    if(Near(expected,found)){
                        matched++;if(expected==0)miss++;else hit++;
                    }
                }
            }
            Check(matched==48&&miss>0&&hit>0,
                "48 dikey kesitte gerçek yem üçgenleri dünya koordinatlarında bağımsız hesapla eşleşiyor");
            bird.Bowl=new double[4];home.Update(bird,motion);
            Check(home.FoodCrossing(centre+up,centre-up)==0,
                "Boş kap, metal taban ve ayrılmış yem parçaları sinyal üretmiyor");
            bird.Bowl[0]=20;home.Update(bird,motion);
            var sense=bird.Attention.Bill;
            double fraction=home.VerticalReference(centre+up,centre-up);
            sense.Observe(1,centre+up,home);sense.Observe(1.1,centre-up,home);
            double instant=sense.LastCrossing.Value;
            Check(fraction>0&&Near(instant,1+fraction*.1)&&Near(sense.LastInterval.Value,.1)&&
                sense.Current(1.1)&&!sense.Current(1.201),
                "İki konum arasında kalan kesişme örnek saatleriyle birlikte ölçülüyor");
            sense.Observe(1.1,centre+up,home);sense.Observe(1.15,centre+up,home);
            Check(sense.LastCrossing==instant,"Aynı andaki düzeltme yeni kesişme üretmiyor");
            sense.Observe(1.3,centre-up,home);
            Check(!sense.Measured&&!sense.LastCrossing.HasValue,"Uzun boşlukta gaga yoluna temas eklenmiyor");
            bird.Bowl[0]=19;home.Update(bird,motion);
            sense.Observe(1.35,centre+up,home);
            Check(!sense.Measured&&!sense.LastCrossing.HasValue,"Değişen yem yüzeyleri arasında kesişme çıkarılmıyor");
            sense.Observe(1.4,centre-up,home);sense.Observe(1.39,centre+up,home);
            bool reset=!sense.Measured&&!sense.LastCrossing.HasValue;
            sense.Observe(1.41,new Point3D(double.NaN,0,0),home);
            Check(reset&&!sense.Measured&&!sense.LastInterval.HasValue,"Geri giden saat ve geçersiz konum gaga izini kesiyor");
            var clock=DateTime.UtcNow;var inputs=new CareSignals();
            Func<bool,string> read=fresh=>CareReading.Read(bird,clock,inputs,fresh,false,clock,0,false,false,clock,0).BillDetail;
            At(bird,2);sense.Observe(1.95,centre+up,home);sense.Observe(2,centre-up,home);
            var seed=bird.Seed;var action=bird.Action;var goal=bird.Target;
            string detail=read(true);
            Check(detail!=null&&detail.Contains("son kesişme")&&detail==read(true)&&read(false)==null&&
                bird.Seed==seed&&bird.Action==action&&bird.Target==goal&&bird.Eaten==0&&bird.Bowl[0]==19,
                "Panel okuması karar, yem aktarımı veya yeni duyusal belirti oluşturmuyor");
            bird.Attention.Clear();
            Check(!sense.Measured&&!sense.LastCrossing.HasValue&&read(true)==null,
                "Oturum bitince gaga izi temizleniyor");
            var observations=new List<double[]>();
            var rows=BillSweeps(observations);
            BillClearanceChecks(observations);
            int[] cases={8,10,9,7,13,13,6,13,13,3,13,13};
            int total=0,crossed=0;
            for(int j=0;j<rows.Length;j++){
                var row=rows[j];
                if(row[3]!=13||row[4]!=cases[j/3])throw new Exception("Bill geometry changed in row "+j);
                total+=(int)row[3];crossed+=(int)row[4];
            }
            int stable=0;
            for(int j=0;j<rows.Length;j+=3)
                if(rows[j][5]==rows[j+1][5]&&rows[j][5]==rows[j+2][5])stable++;
            int complete=0,verified=0;
            foreach(var row in rows){
                if(row[6]==8191&&row[8]>=0&&row[9]>=row[8])complete++;
                verified+=(int)row[7];
            }
            Check(complete==36&&verified==156,
                "156 yaklaşmada gaga yüzeyi üç hızda da kesişiyor, ilk 25 Hz örneğinde bağımsız kenar testi de doğruluyor");
            Check(stable==12,"Her yem ve dolulukta aynı 13 yaklaşma üç ölçüm hızında da aynı sonucu veriyor");
            Console.WriteLine("    Gaga · {0} iniş, {1} yüzey kesişimi",total,crossed);
            Check(rows.Length==36&&total==468&&crossed==363,
                "Yem hareketinin alt noktasına ulaşmak her örnekte yüzey kesişimi kanıtlamıyor");
        }
    }
}
