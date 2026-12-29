using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    sealed partial class PerchFurniture
    {
        // Independent positive witness in world space. A strict interior
        // edge crossing suffices here. Coplanar pairs have separate tests.
        static bool Pierces(Point3D start,Point3D end,Point3D a,Point3D b,Point3D c){
            Vector3D ray=end-start,u=b-a,v=c-a;
            var p=Vector3D.CrossProduct(ray,v);
            double det=Vector3D.DotProduct(u,p);
            if(Math.Abs(det)<1e-18)return false;
            var s=start-a;
            var q=Vector3D.CrossProduct(s,u);
            double x=Vector3D.DotProduct(s,p)/det,y=Vector3D.DotProduct(ray,q)/det;
            double t=Vector3D.DotProduct(v,q)/det;
            return x>0&&y>0&&x+y<1&&t>0&&t<1;
        }
        internal bool PiercingReference(BillPatch patch,Matrix3D pose){
            patch.Place(pose);
            foreach(var part in food.Children){
                var piece=part==bed?(GeometryModel3D)bed.Children[0]:(GeometryModel3D)part;
                var m=piece.Transform.Value;
                if(part==bed)m.Append(bedSize.Value);
                m.Append(foodLevel.Value);
                var mesh=(MeshGeometry3D)piece.Geometry;
                var indices=mesh.TriangleIndices;
                var box=foodLevel.TransformBounds(part.Bounds);
                if(!box.IntersectsWith(patch.Bounds))continue;
                var vertices=new Point3D[mesh.Positions.Count];
                mesh.Positions.CopyTo(vertices,0);m.Transform(vertices);
                for(int i=0;i<patch.Count;i++){
                    var f=patch.Face(i);
                    if(!f.Bounds.IntersectsWith(box))continue;
                    for(int j=0;j<indices.Count;j+=3){
                        var a=vertices[indices[j]];var b=vertices[indices[j+1]];var c=vertices[indices[j+2]];
                        if(Pierces(a,b,f.A,f.B,f.C)||Pierces(b,c,f.A,f.B,f.C)||Pierces(c,a,f.A,f.B,f.C)||
                            Pierces(f.A,f.B,a,b,c)||Pierces(f.B,f.C,a,b,c)||Pierces(f.C,f.A,a,b,c))return true;
                    }
                }
            }
            return false;
        }
    }

    public static partial class Checks
    {
        static void BillPatchChecks(){
            var a=new Point3D();var b=new Point3D(2,0,0);var c=new Point3D(0,2,0);
            var one=new BillFace(a,b,c);var reverse=new BillFace(c,b,a);
            var away=new BillFace(new Point3D(2,2,0),new Point3D(2,.1,0),new Point3D(.1,2,0));
            var inPlane=new BillFace(new Point3D(.1,.1,0),new Point3D(.4,.1,0),new Point3D(.1,.4,0));
            var up=new Vector3D(0,0,1);
            Check(!one.Meets(away)&&!away.Meets(reverse)&&one.Meets(inPlane)&&inPlane.Meets(reverse)&&
                one.Meets(new BillFace(a,b,b+up))&&one.Meets(new BillFace(c,c+up,c+(b-a)))&&
                !one.Meets(new BillFace(a,b,b))&&!one.Meets(new BillFace(a,b,a+(b-a)*.1)),
                "Eş düzlemli ayrık üçgenler, iç içe yüzler, tek köşe, kenar ve çökmüş üçgenler ayırt ediliyor");
            var gap=up*Math.Pow(2,-41);
            var line=new BillFace(new Point3D(-1,1,-1),new Point3D(3,1,-1),new Point3D(1,1,2));
            Check(one.Meets(line)&&line.Meets(reverse)&&!one.Meets(new BillFace(a+gap,b+gap,c+gap))&&
                !one.Meets(new BillFace(a,new Point3D(double.NaN,1,0),c)),
                "Ters sıralanmış yüzlerde çapraz kesişme var, küçük boşluk ve geçersiz üçgende yok");
            var model=new Plumage();var patch=model.Bill;
            Check(patch.RigidCount==144&&patch.Count==581,
                "Gaga maskesi 144 sabit ve 437 hareketli üçgenden oluşuyor");
            var unity=Matrix3D.Identity;
            model.PoseJaw(0);patch.Place(unity);
            var before=new BillFace[patch.Count];
            for(int i=0;i<patch.Count;i++)before[i]=patch.Face(i);
            model.PoseJaw(8);patch.Place(unity);
            int changed=0,rigid=0;
            for(int i=0;i<patch.Count;i++){
                var old=before[i];var current=patch.Face(i);
                if(old.A!=current.A||old.B!=current.B||old.C!=current.C){
                    changed++;if(i<patch.RigidCount)rigid++;
                }
            }
            Check(changed==437&&rigid==0,"Ağız açıldığında yalnız hareketli üçgenler güncelleniyor");
            var home=new PerchFurniture();var bird=Fresh();var motion=new BirdMotion();
            bird.Bowl=new double[]{16,1,1,1};home.Update(bird,motion);
            var centre=PerchFurniture.Contents(bird,false);
            var pose=Matrix3D.Identity;
            pose.Translate(centre-FeedingPose.Hook);
            bool intersects=home.BillOverlap(patch,pose)&&home.PiercingReference(patch,pose);
            var raised=pose;raised.Translate(up*.7);
            Check(intersects&&!home.BillOverlap(patch,raised),
                "Karışık kapta yüzey teması dünya uzayında doğrulanıyor, uzaktaki gaga ayrılıyor");
            bird.Bowl=new double[4];home.Update(bird,motion);
            Check(!home.BillOverlap(patch,pose),"Yem çıkarıldığında çelik kap yüzey sinyali oluşturmuyor");
            var signal=bird.Attention.Bill;
            signal.Observe(1.90,centre,home,0,true);
            signal.Observe(1.96,centre,home,0,true);
            signal.Observe(1.96,centre,home,0,false);
            Check(signal.PatchNow==false&&signal.LastPatch==1.90&&!signal.LastCrossing.HasValue,
                "Aynı andaki düzeltilmiş ölçüm önceki ayrı örneği koruyor");
            signal.Observe(2.01,centre,home,.2,true);
            Check(signal.PatchNow==true&&signal.LastPatch==2.01&&Near(signal.PatchLag.Value,.10)&&
                !signal.TransferLag.HasValue,"Sonraki görüntü önceden tamamlanan aktarımın kanıtına dönüşmüyor");
            signal.Observe(2.19,centre,home,.2,false);
            Check(!signal.LastPatch.HasValue&&!signal.PatchLag.HasValue&&signal.PatchNow==false,
                "Uzun aralıkta kesişme geçmişi kapanıyor, yeni örnek ayrı okunuyor");
            signal.Observe(2.23,centre,home,.2,true);
            signal.Observe(2.24,centre,home,.2,true);
            signal.Observe(2.28,centre,home,.2,true);
            Check(signal.PatchStartAfter==2.19&&signal.PatchStartBy==2.23&&signal.LastPatch==2.28,
                "Tekrarlı kesişmeler yeni başlangıç üretmiyor");
            signal.Observe(2.30,centre,home,.2,false);
            signal.Observe(2.34,centre,home,.2,true);
            bool updated=signal.PatchStartAfter==2.30&&signal.PatchStartBy==2.34;
            signal.Observe(2.34,centre,home,.2,false);
            Check(updated&&signal.PatchStartBy==2.23&&signal.LastPatch==2.28,
                "Aynı andaki düzeltme geçici kesişmenin başlangıcını da geri alıyor");
            bird.Bowl[0]=1;home.Update(bird,motion);
            signal.Observe(2.37,centre,home,.2,true);
            Check(signal.LastPatch==2.37&&!signal.PatchStartBy.HasValue&&!signal.PatchStartAfter.HasValue,
                "Yeni doluluktaki ilk görüntüde bulunan kesişmeye başlangıç uydurulmuyor");
            signal.Observe(2.40,centre,home,.2,false);
            signal.Observe(2.43,centre,home,.2);
            signal.Observe(2.45,centre,home,.2,true);
            Check(!signal.PatchStartAfter.HasValue&&!signal.PatchStartBy.HasValue,
                "Ölçülmeyen bir kare temassız sayılmıyor");
        }
    }
}
