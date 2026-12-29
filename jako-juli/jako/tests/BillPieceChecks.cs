using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;

namespace Tunek
{
    sealed partial class PerchFurniture
    {
        // World-space edge crossings. Identify each item by the actual
        // attached instance, independently of its slot and shared mesh.
        internal HashSet<Model3D> PieceReference(BillPatch patch,Matrix3D pose,BillContact c){
            patch.Place(pose);
            var fixedSet=new HashSet<Model3D>();var movingSet=new HashSet<Model3D>();
            foreach(var part in food.Children){
                var box=foodLevel.TransformBounds(part.Bounds);
                if(!box.IntersectsWith(patch.Bounds))continue;
                var piece=part==bed?(GeometryModel3D)bed.Children[0]:(GeometryModel3D)part;
                var m=piece.Transform.Value;
                if(part==bed)m.Append(bedSize.Value);
                m.Append(foodLevel.Value);
                var mesh=(MeshGeometry3D)piece.Geometry;
                var vertices=new Point3D[mesh.Positions.Count];
                mesh.Positions.CopyTo(vertices,0);m.Transform(vertices);
                var indices=mesh.TriangleIndices;
                for(int j=0;j<indices.Count;j+=3){
                    var a=vertices[indices[j]];var b=vertices[indices[j+1]];var d=vertices[indices[j+2]];
                    var face=new BillFace(a,b,d);
                    if(!face.Bounds.IntersectsWith(patch.Bounds))continue;
                    for(int i=0;i<patch.Count;i++){
                        var f=patch.Face(i);
                        if(!f.Bounds.IntersectsWith(face.Bounds))continue;
                        var set=i<patch.RigidCount?fixedSet:movingSet;
                        if(set.Contains(part))continue;
                        if(Pierces(a,b,f.A,f.B,f.C)||Pierces(b,d,f.A,f.B,f.C)||Pierces(d,a,f.A,f.B,f.C)||
                            Pierces(f.A,f.B,a,b,d)||Pierces(f.B,f.C,a,b,d)||Pierces(f.C,f.A,a,b,d))
                            set.Add(part);
                    }
                    if(fixedSet.Contains(part)&&movingSet.Contains(part))break;
                }
            }
            int bulk=(fixedSet.Remove(bed)?1:0)+(movingSet.Remove(bed)?2:0);
            int shared=0;foreach(var p in fixedSet)if(movingSet.Contains(p))shared++;
            if((int)c.Bed!=bulk||c.FixedPieces!=fixedSet.Count||c.FlexiblePieces!=movingSet.Count||
                c.SharedPieces!=shared)throw new Exception("World-space piece sets");
            fixedSet.UnionWith(movingSet);
            return fixedSet;
        }
    }

    public static partial class Checks
    {
        static BillContact Slots(params int[] indices){
            var c=new BillContact();
            foreach(int i in indices)c.Include(i,BillParts.Both);
            return c;
        }
        static void BillPieceChecks(){
            BillAdaptationChecks();
            var rows=BillPieceRows();
            BillRateChecks(rows);
            int split=0,one=0,many=0,bed=0,mixed=0,noneAcross=0,oneAcross=0,manyAcross=0;
            for(int i=0;i<rows.Length;i+=2){
                var start=rows[i];var r=rows[i+1];
                if(start[4]!=0||r[4]!=1||r[3]!=start[3]||start[12]!=start[11]||start[13]!=0||
                    r[11]!=r[8]+r[9]-r[10]||!Near(r[13],r[5]-start[5]))throw new Exception("Piece series "+i);
                if(r[0]>=4){if(r[7]==3&&r[10]>0)mixed++;continue;}
                if(r[7]==3&&r[11]==0){bed++;continue;}
                if(r[10]==0&&r[8]>0&&r[9]>0)split++;
                if(r[10]==1)one++;
                if(r[10]>1)many++;
                if(r[12]==0)noneAcross++;
                if(r[12]==1)oneAcross++;
                if(r[12]>1)manyAcross++;
            }
            Check(rows.Length==364&&split==8&&one==7&&many==115&&bed==26&&mixed==13,
                "Sabit ve esneyen gaga bölgelerinin aynı taneye, farklı tanelere ve pelet tabakasına teması ayrı ölçülüyor");
            Check(noneAcross==13&&oneAcross==29&&manyAcross==88,
                "130 yaklaşmada ilk kesişmeden en derin örneğe kadar her karede bulunan taneler izleniyor");
            var b=Fresh();var scene=new PerchFurniture();var motion=new BirdMotion();
            b.Bowl=new double[]{20,0,0,0};scene.Update(b,motion);
            var a=b.Attention.Bill;
            Action<double,BillContact> sample=(t,c)=>a.Observe(t,new Point3D(),scene,0,true,null,c);
            sample(1,Slots(1,64,65,128,129,168,171));sample(1.04,Slots(1,65,129,171));
            sample(1.08,Slots(1,65,129));
            bool three=a.CommonPieces==3;
            sample(1.08,Slots(64,128,168,171));
            bool replaced=a.CommonPieces==1&&Near(a.SampleSpan.Value,.08);
            sample(1.12,Slots(168));
            Check(three&&replaced&&a.CommonPieces==0,"Aynı andaki düzeltme yeniden hesaplanıyor, komşu taneler zincir oluşturmuyor");
            sample(1.12,Slots(171));
            At(b,1.12);
            var at=DateTime.UtcNow;
            var panel=CareReading.Read(b,at,new CareSignals(),true,false,at,0,false,false,at,0);
            Check(a.CommonPieces==1&&panel.BillDetail.Contains("ortak tane sayısı 1")&&b.Eaten==0&&b.Bowl[0]==20,
                "Panel ölçülen ortak taneyi gösteriyor ve miktarı değiştirmiyor");
            b.Bowl[0]=18;scene.Update(b,motion);
            sample(1.16,Slots(1));
            Check(a.CommonPieces==1&&a.SampleSpan==0,"Doluluk değişince yeni tanenin sıra numarası eski yüzeye bağlanmıyor");
            a.Observe(1.2,new Point3D(),scene,0,false);sample(1.24,Slots(2));
            bool detached=a.CommonPieces==1&&a.SampleSpan==0;
            a.Observe(1.28,new Point3D(),scene,0,true);bool missing=!a.Contact.HasValue&&!a.CommonPieces.HasValue;
            sample(1.32,Slots(3,4));sample(1.6,Slots(5));
            Check(detached&&missing&&a.CommonPieces==1&&a.SampleSpan==0,"Ayrılma, eksik ayrıntı ve ölçüm arası eski izleri sonlandırıyor");
            sample(1.64,Slots(5,193));
            a.Observe(1.68,new Point3D(),scene,0,true,null,Slots(193));
            Check(!a.CommonPieces.HasValue,"Ölçüm alanına sığmayan sıra numarası başka tanenin yerine yazılmıyor");
            a.Clear();
            Check(!a.Contact.HasValue&&!a.CommonPieces.HasValue&&!a.SampleSpan.HasValue,"Duyusal kayıt sıfırlanınca tane bilgisi kalmıyor");
        }
        // Static samples at the first positive frame and at the first full
        // dip on a 25 Hz grid. Both sensors see identical sampled geometry
        // there. One also sees the three intervening 100 Hz observations.
        static double[][] BillPieceRows(){
            var rows=new List<double[]>();
            var home=new PerchFurniture();
            var model=new Plumage();
            const int hz=100;
            for(int mix=0;mix<6;mix++)
            foreach(double amount in new[]{1.0,20,39}){
                if(mix>=4&&amount!=20)continue;
                int dip=0;
                HashSet<Model3D> common=null;
                foreach(int onset in new[]{37,200,1193}){
                    var b=Fresh();b.Action=Act.Yiyor;b.Station=b.Target=Place.Yemlik;b.Duration=18;
                    b.Bowl=new double[4];b.Meal=(Food)(mix%4);
                    if(mix<4)b.Bowl[mix]=amount;
                    else b.Bowl=mix==4?new double[]{5,5,5,5}:new double[]{14,4,1,1};
                    var motion=new BirdMotion();
                    home.Update(b,motion);
                    bool measuring=false,found=false;
                    var signal=b.Attention.Bill;
                    var dense=new BillSense();
                    int firstFixed=-1,firstFlexible=-1;
                    for(int i=0;i<15*hz;i++){
                        double age=i/(double)hz;
                        b.Elapsed=(int)age;b.Time=onset+b.Elapsed;b.Fraction=age-b.Elapsed;
                        motion.Sample(b,onset+age,true);
                        if(motion.Dip==0){
                            measuring=true;found=false;signal.Clear();dense.Clear();
                            firstFixed=firstFlexible=-1;
                            continue;
                        }
                        if(!measuring)continue;
                        model.PoseJaw(motion.Gape);
                        var pose=FeedingPose.HeadTransform(motion);pose.Append(FeedingPose.BodyTransform(motion));
                        BillContact c;
                        bool any=home.BillOverlap(model.Bill,pose,true,out c);
                        dense.Observe(onset+age,FeedingPose.Tip(motion),home,0,any,null,c);
                        if(firstFixed<0&&(c.FixedPieces>0||(c.Bed&BillParts.Fixed)!=0))firstFixed=i;
                        if(firstFlexible<0&&(c.FlexiblePieces>0||(c.Bed&BillParts.Flexible)!=0))firstFlexible=i;
                        if(i%4!=0)continue;
                        if(any!=c.Any||any!=home.BillOverlap(model.Bill,pose))
                            throw new Exception("Inconsistent bill overlap");
                        signal.Observe(onset+age,FeedingPose.Tip(motion),home,0,any,null,c);
                        if(!any){
                            if(found)throw new Exception("Gap in sampled dip");
                            continue;
                        }
                        if(dip==0){
                            var witnesses=home.PieceReference(model.Bill,pose,c);
                            if(!found)common=witnesses;else common.IntersectWith(witnesses);
                            if(signal.CommonPieces!=common.Count)throw new Exception("Different piece identities");
                        }
                        if(found&&motion.Dip!=1)continue;
                        var response=signal.Adaptation.Value;
                        var a=response.Fixed;var d=response.Flexible;
                        var denseA=dense.Adaptation.Value.Fixed;var denseD=dense.Adaptation.Value.Flexible;
                        rows.Add(new[]{(double)mix,amount,onset,dip,found?1:0,age,motion.Gape,
                            (double)c.Bed,c.FixedPieces,c.FlexiblePieces,c.SharedPieces,c.Pieces.Count.Value,
                            signal.CommonPieces.Value,signal.SampleSpan.Value,
                            a.Changed?1:0,a.Low,a.High,d.Changed?1:0,d.Low,d.High,
                            denseA.Low,denseA.High,denseD.Low,denseD.High,firstFixed,firstFlexible});
                        if(motion.Dip==1){
                            if(!found)throw new Exception("No observation before full dip");
                            dip++;measuring=false;
                        }
                        found=true;
                    }
                    if(b.Eaten!=0)throw new Exception("Changed crop");
                }
                if(dip!=13)throw new Exception("Incomplete dip series");
            }
            return rows.ToArray();
        }
    }
}
