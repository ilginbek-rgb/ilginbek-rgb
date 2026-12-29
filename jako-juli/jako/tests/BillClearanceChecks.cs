using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static BillFace Higher(BillFace f,double d){
            var v=new Vector3D(0,d,0);
            return new BillFace(f.A+v,f.B+v,f.C+v);
        }
        static void BillClearanceChecks(List<double[]> samples){
            var a=new Point3D();var b=new Point3D(2,0,0);var c=new Point3D(0,0,2);
            var flat=new BillFace(a,b,c);
            var slope=new BillFace(new Point3D(-1,1,1),new Point3D(3,5,1),new Point3D(2,4,3));
            Check(Near(BillClearance.Raise(flat,slope,0),3)&&
                Near(BillClearance.Raise(new BillFace(c,b,a),slope,0),3)&&
                Near(BillClearance.Raise(flat,slope,4),4),
                "İki izdüşümde de iç köşe yokken en yüksek fark kenarların kesişiminde bulunuyor");
            var wall=new BillFace(a,new Point3D(2,-2,0),new Point3D(0,2,0));
            var parallel=new BillFace(new Point3D(1,3,0),new Point3D(3,-1,0),new Point3D(1,1,0));
            var perpendicular=new BillFace(new Point3D(1,2,-1),new Point3D(1,2,1),new Point3D(1,-1,0));
            Check(Near(BillClearance.Raise(wall,parallel,0),4)&&
                Near(BillClearance.Raise(wall,perpendicular,0),3)&&
                Near(BillClearance.Raise(flat,wall,0),2),
                "Dik üçgenler çizgiye izdüşünce paralel ve çapraz kenarlar ayrı çözülüyor");
            var top=Higher(flat,1.25);
            var outside=new BillFace(new Point3D(2,1,2),new Point3D(2,1,.1),new Point3D(.1,1,2));
            Check(!flat.Meets(top)&&Near(BillClearance.Raise(flat,top,0),1.25)&&
                BillClearance.Raise(top,flat,0)==0&&BillClearance.Raise(flat,outside,0)==0&&
                BillClearance.Raise(flat,flat,0)==0&&BillClearance.Raise(flat,new BillFace(top.A,top.A,top.B),0)==0,
                "Üstte ayrı duran yüzey açıklık gerektirebilir, çökmüş ve yandaki üçgenler ise yük eklemiyor");
            // Cross-check the computed boundary using the previous,
            // independent separating-axis predicate at two nearby poses.
            var rng=new Random(5117);
            Func<double,Point3D> draw=h=>new Point3D(rng.NextDouble(),h+rng.NextDouble(),rng.NextDouble());
            int positive=0,negative=0;
            for(int i=0;i<2000;i++){
                var low=new BillFace(draw(0),draw(0),draw(0));
                var high=new BillFace(draw(2),draw(2),draw(2));
                double d=BillClearance.Raise(low,high,0);
                if(d==0){negative++;continue;}
                if(d<1||d>3||!Higher(low,d-1e-8).Meets(high)||Higher(low,d+1e-8).Meets(high))
                    throw new Exception("Bill boundary "+i);
                positive++;
            }
            Check(positive>500&&negative>100&&positive+negative==2000,
                "İki bin üçgen çiftinde pozitif sınırlar bağımsız ayırıcı eksen hesabıyla doğrulandı");
            var home=new PerchFurniture();var bird=Fresh();var motion=new BirdMotion();
            var model=new Plumage();model.PoseJaw(8);
            bird.Bowl=new double[]{16,1,1,1};home.Update(bird,motion);
            var anchor=PerchFurniture.Contents(bird,false);
            var pose=Matrix3D.Identity;pose.Translate(anchor-FeedingPose.Hook);
            double? bound;
            bool hit=home.SampleBill(model.Bill,pose,out bound);
            double lift=home.VerticalClearance(model.Bill,pose);
            var up=pose;up.OffsetY+=lift;
            var down=pose;down.OffsetY-=.02;
            Check(hit&&lift>0&&Near(bound.Value,lift)&&home.VerticalClearance(model.Bill,up)<1e-11&&
                Near(home.VerticalClearance(model.Bill,down),lift+.02),
                "Karışık kapta ötelenen yüzeyin dikey sınırı aynı miktarda değişiyor");
            bird.Bowl=new double[4];home.Update(bird,motion);
            Check(!home.SampleBill(model.Bill,pose,out bound)&&!bound.HasValue&&home.VerticalClearance(model.Bill,pose)==0,
                "Boş kapta önceki yem yüzeyinden mesafe kalmıyor");
            var signal=bird.Attention.Bill;
            signal.Observe(1,anchor,home,0,true,.03);
            signal.Observe(1.02,anchor,home,0,true,.07);
            signal.Observe(1.02,anchor,home,0,true,.02);
            for(int i=1;i<=16;i++)signal.Observe(1.02+i*.01,anchor,home,0,true,.02);
            Check(signal.PeakClearance==.03,
                "Aynı andaki düzeltilen ölçüm ve yinelenen örnekler en yüksek mesafeyi şişirmiyor");
            signal.Observe(1.21,anchor,home,0,false);
            signal.Observe(1.23,anchor,home,0,true,.011);
            bool next=signal.PeakClearance==.011;
            bird.Bowl[0]=1;home.Update(bird,motion);
            signal.Observe(1.24,anchor,home,0,true,.009);
            bool refill=signal.PeakClearance==.009;
            signal.Observe(1.5,anchor,home,0,true,double.NaN);
            Check(next&&refill&&!signal.PeakClearance.HasValue,
                "Ayrılma, yeni doluluk ve zaman boşluğu eski en yüksek değeri yeni temasa taşımıyor");
            int verified=0,stable=0;
            var depth=new Dictionary<int,double>();
            var totals=new double[3];
            foreach(var r in samples){
                if(r[5]<=0||r[5]>r[6]||r[7]!=0||r[8]!=1||!Near(r[6],r[10])||!Near(r[6],r[11]))
                    throw new Exception("Clearance pair "+verified);
                int key=((int)r[0]*40+(int)r[1])*13+(int)r[4];
                if(r[2]==25)depth.Add(key,r[6]);
                else if(Near(r[6],depth[key]))stable++;
                totals[r[2]==25?0:r[2]==50?1:2]+=r[5]/r[9];
                verified++;
            }
            Check(verified==468&&depth.Count==156&&stable==312,
                "156 yolda son mesafe üç hızda eşleşiyor, sınırın iki yanındaki yüzeyler beklenen sonucu veriyor");
            Check(totals[0]>totals[1]&&totals[1]>totals[2],
                "Kesişmenin görüldüğü ilk örneğin ortalaması ölçüm hızına duyarlı");
        }
    }
}
