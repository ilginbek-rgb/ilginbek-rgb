using System;
using System.Collections.Generic;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        // Reconstruct from the joint integrator. Only sampled contact
        // and the resulting posture enter the short-term memory.
        static Matrix3D MealBody(Bird b,BirdMotion m,CervicalMotor motor,GazeMotion gaze,int onset,int i,int hz){
            b.Elapsed=i/hz;b.Time=onset+b.Elapsed;b.Fraction=i/(double)hz-b.Elapsed;
            double now=b.ObservationTime;
            m.Sample(b,now,true,0,motor);
            motor.Body(m,now);b.Room.PlaceFeet(m,.94);gaze.Update(b,m,now);motor.Head(m,b);m.FitRelease();
            return FeedingPose.BodyTransform(m);
        }
        static double[][] BillLiftRows(){
            var rows=new List<double[]>();
            var home=new PerchFurniture();var model=new Plumage();
            const double scale=100/(2*PerchFurniture.RimRadius);
            foreach(int hz in new[]{25,100})
            foreach(double amount in new[]{1.0,20,39})
            foreach(int onset in new[]{37,200,1193}){
                var b=Fresh();b.Action=Act.Yiyor;b.Station=b.Target=Place.Yemlik;b.Duration=26;
                b.Bowl=new double[]{amount,0,0,0};b.Meal=Food.Pelet;
                var motion=new BirdMotion();var motor=new CervicalMotor();var gaze=new GazeMotion();
                var sense=b.Attention.Bill;
                int count=0;double sum=0;
                var seed=b.Seed;var intent=b.Mind.Intention;
                for(int i=0;i<25*hz&&count<5;i++){
                    var body=MealBody(b,motion,motor,gaze,onset,i,hz);
                    if(i==0)home.Update(b,motion);
                    model.PoseJaw(motion.Gape);
                    var skull=FeedingPose.HeadTransform(motion);skull.Append(body);
                    BillContact detail;
                    bool on=home.BillOverlap(model.Bill,skull,true,out detail);
                    var tip=skull.Transform(FeedingPose.Hook);
                    var p=new BillPosture(body,FeedingPose.LocalTip(motion));
                    if(!Near(p.Height,tip.Y))throw new Exception("Bill height");
                    sense.Observe(b.ObservationTime,tip,home,0,on,null,detail,p);
                    var lift=sense.Lift;
                    if(lift.Count==count)continue;
                    if(count==0&&(lift.PartError.HasValue||lift.Cancelled.HasValue))throw new Exception("Untrained movement");
                    if(count>0){
                        var e=lift.PartError.Value;
                        if(!Near(e.X+e.Y+e.Z,lift.Error.Value)||
                            !Near(Math.Abs(lift.Error.Value)+2*lift.Cancelled.Value,Math.Abs(e.X)+Math.Abs(e.Y)+Math.Abs(e.Z)))
                            throw new Exception("Component residuals");
                    }
                    if(!on||lift.Count!=count+1||!Near(lift.Rise,lift.Base+lift.Rotation+lift.Neck)||
                        lift.Error.HasValue!=(count>0)||count>0&&!Near(lift.Error.Value,lift.Rise-sum/count))
                        throw new Exception("Posture memory");
                    sum+=lift.Rise;count++;
                    rows.Add(new[]{(double)hz,amount,onset,count,lift.Angle,lift.Rise*scale,
                        lift.Base*scale,lift.Rotation*scale,lift.Neck*scale,
                        lift.Expected*scale,lift.Error.GetValueOrDefault()*scale,
                        lift.PartError.GetValueOrDefault().X*scale,lift.PartError.GetValueOrDefault().Y*scale,
                        lift.PartError.GetValueOrDefault().Z*scale,lift.Cancelled.GetValueOrDefault()*scale});
                }
                if(count!=5||b.Seed!=seed||b.Mind.Intention!=intent||b.Action!=Act.Yiyor||
                    b.Station!=Place.Yemlik||b.Target!=Place.Yemlik||b.Eaten!=0||b.Bowl[0]!=amount)
                    throw new Exception("Posture fixture");
            }
            return rows.ToArray();
        }
        // Match the sampling interval and number of visits in round 1d.
        // An internal 3-D axis is not the contour seen by a camera.
        static double PostureMedian(List<double> a){
            a.Sort();return .5*(a[(a.Count-1)/2]+a[a.Count/2]);
        }
        static double[][] BillInclinationRows(){
            var rows=new List<double[]>();
            foreach(double amount in new[]{1.0,20,39})
            foreach(int onset in new[]{37,200,1193}){
                var b=Fresh();b.Action=Act.Yiyor;b.Station=b.Target=Place.Yemlik;b.Duration=26;
                b.Bowl=new double[]{amount,0,0,0};b.Meal=Food.Pelet;
                var m=new BirdMotion();var motor=new CervicalMotor();var gaze=new GazeMotion();
                var inside=new bool[1600];var angle=new double[1600];
                // Integrate once per series. Shift only the sampling clock.
                for(int i=0;i<inside.Length;i++){
                    var body=MealBody(b,m,motor,gaze,onset,i,100);
                    var axis=body.Transform(FeedingPose.Neck-FeedingPose.Pelvis);
                    angle[i]=180/Math.PI*Math.Atan2(axis.Y,Math.Sqrt(axis.X*axis.X+axis.Z*axis.Z));
                    var hook=body.Transform(FeedingPose.LocalTip(m));
                    double x=hook.X-PerchFurniture.FoodX,z=hook.Z-PerchFurniture.DishZ;
                    const double opening=.245*PerchFurniture.Width;
                    inside[i]=hook.Y<PerchFurniture.Bottom+.221*PerchFurniture.Depth&&x*x+z*z<opening*opening;
                }
                for(int first=0;first<20;first++){
                    var down=new List<double>();var between=new List<double>();
                    int visits=0;bool closed=false;
                    for(int i=first;i<inside.Length;i+=20){
                        if(inside[i]){
                            if(i<20||!inside[i-20])visits++;
                            down.Add(angle[i]);
                        }else if(visits==4){closed=true;break;}
                        else if(visits>0)between.Add(angle[i]);
                    }
                    if(!closed||between.Count==0)throw new Exception("Incomplete posture sample");
                    double low=PostureMedian(down),high=PostureMedian(between);
                    rows.Add(new[]{amount,onset,first*10,down.Count,between.Count,low,high,high-low});
                }
            }
            return rows.ToArray();
        }
        static void BillLiftChecks(){
            BackProfileChecks();
            var angles=BillInclinationRows();
            foreach(var r in angles)if(!(r[3]>=4&&r[4]>=1&&Math.Abs(r[6]-r[5]-r[7])<1e-10))
                throw new Exception("Posture sample accounting");
            Check(angles.Length==180,"Dokuz duruş dizisinde saat 20 kez kaydırılıyor, her seferinde dört ziyaret ve üç ara ölçülüyor");
            var rows=BillLiftRows();
            Check(rows.Length==90,"90 dönüşte en yüksek noktadaki gaga hareketi üç katkının toplamı, tahmin önceden sabit");

            // Equal rises, first by translation and then by motion relative
            // to the trunk. One scalar average misses the full change.
            var test=new BillLift();var up=new Vector3D(0,1,0);
            var tr=Matrix3D.Identity;tr.Translate(up);
            var neutral=new BillPosture(Matrix3D.Identity,FeedingPose.Pelvis);
            test.Observe(false,true,false,neutral);
            test.Observe(true,false,false,new BillPosture(tr,FeedingPose.Pelvis));
            test.Observe(false,true,false,neutral);
            test.Observe(true,false,false,new BillPosture(Matrix3D.Identity,FeedingPose.Pelvis+up));
            test.Observe(false,true,false,neutral);
            Check(test.Count==2&&Near(test.Error.Value,0)&&Near(test.Cancelled.Value,1)&&
                Near(test.PartError.Value.X,-1)&&Near(test.PartError.Value.Z,1),
                "Aynı yükselişte leğen kemiğinin yerini boyun alınca toplam hata sıfır, bileşenler farklı");
            test.Observe(true,false,false,new BillPosture(tr,FeedingPose.Pelvis));
            test.Observe(false,true,false,neutral);
            Check(Near(test.Cancelled.Value,.5)&&Near(test.PartError.Value.X,.5)&&Near(test.PartError.Value.Z,-.5),
                "Üçüncü gözlem yalnız önceki iki hareketi kullanıyor");

            // Independent counterfactuals. Change each transform first,
            // then take the mean of the two orders.
            int combinations=0;
            foreach(double pitch in new[]{-32.0,0,19,45})
            foreach(double bank in new[]{-18.0,0,9})
            foreach(double yaw in new[]{-150.0,-33,0,78})
            foreach(double bend in new[]{-20.0,0,51}){
                var a=new BirdMotion{Pitch=21,Yaw=73,HeadTilt=15,HeadTurn=-19,Height=.2};
                var b=new BirdMotion{Pitch=pitch,Lean=bank,Yaw=yaw,HeadTilt=bend,
                    HeadTurn=75,HeadRoll=-12,HeadReach=.07,Height=.28};
                var x=FeedingPose.BodyTransform(a);var y=FeedingPose.BodyTransform(b);
                var u=FeedingPose.LocalTip(a);var v=FeedingPose.LocalTip(b);
                var one=new BillPosture(x,u);var two=new BillPosture(y,v);
                var lift=new BillLift();
                lift.Observe(false,true,false,one);lift.Observe(true,false,false,two);
                lift.Observe(false,true,false,one);
                double baseAndTrunk=.5*((y.Transform(u).Y-x.Transform(u).Y)+(y.Transform(v).Y-x.Transform(v).Y));
                double head=.5*((x.Transform(v).Y-x.Transform(u).Y)+(y.Transform(v).Y-y.Transform(u).Y));
                if(Math.Abs(lift.Base+lift.Rotation-baseAndTrunk)>1e-12||Math.Abs(lift.Neck-head)>1e-12||
                    Math.Abs(lift.Rise-(y.Transform(v).Y-x.Transform(u).Y))>1e-12)
                    throw new Exception("Endpoint decomposition");
                combinations++;
            }
            Check(combinations==144,"144 farklı gövde ve baş duruşunda eklemleri iki sırayla değiştirince katkılar doğrulanıyor");

            var bird=Fresh();var scene=new PerchFurniture();var m=new BirdMotion();
            bird.Bowl=new double[]{20,0,0,0};scene.Update(bird,m);
            var sense=bird.Attention.Bill;
            Action<double,double,bool> pose=(time,h,hit)=>{
                var point=FeedingPose.Pelvis+new Vector3D(0,h,0);
                sense.Observe(time,point,scene,0,hit,null,null,new BillPosture(Matrix3D.Identity,point));
            };
            pose(.01,0,true);pose(.02,5,false);pose(.03,2,true);
            bool initial=sense.Lift.Count==0;
            bird.Bowl[0]=19;scene.Update(bird,m);
            pose(.04,1,true);pose(.05,3,false);pose(.06,4,false);pose(.06,7,false);
            pose(.07,2,false);pose(.08,1,true);
            var first=sense.Lift;
            pose(.08,8,false);
            bool replaced=sense.Lift.Count==0;
            pose(.08,1,true);
            pose(.09,3,false);pose(.10,3,false);pose(.11,1,true);pose(.11,1,true);
            var last=sense.Lift;
            Check(initial&&replaced&&first.Count==1&&!first.Error.HasValue&&Near(first.Rise,6)&&
                last.Count==2&&Near(last.Error.Value,-4)&&Near(last.Expected,4)&&Near(last.Neck,2)&&
                Near(last.Base,0)&&Near(last.Rotation,0)&&Near(last.PartError.Value.Z,-4)&&Near(last.Cancelled.Value,0),
                "İlk eksik temas sayılmıyor, aynı andaki düzeltme doruğu ve öğrenmeyi iki kez işlemiyor");
            pose(.12,3,false);bird.Bowl[0]=18;scene.Update(bird,m);
            pose(.13,4,false);pose(.14,1,true);
            bool interrupted=sense.Lift.Count==2;
            pose(.28,0,true);
            Check(interrupted&&sense.Lift.Count==0,"Yem değişen aradan yükseliş öğrenilmiyor, ölçüm kesilince bellek temizleniyor");
        }
    }
}
