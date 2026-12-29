using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Count only consecutive observations. Preserve split or missing
        // contacts instead of merging every entry in the same motor cycle.
        struct SampleVisit {
            internal int First,Exit,Runs,Count;
            internal void Note(int frame,bool present){
                if(!present)return;
                if(Count==0)First=frame;
                if(Count==0||Exit!=frame)Runs++;
                Exit=frame+1;Count++;
            }
        }
        // Public static geometry. No life tick, transfer, sensory drive,
        // personal recordings or frame capture. Food stays at a fixed level.
        static double[][] MealWindowRows(){
            var rows=new List<double[]>();
            var home=new PerchFurniture();var model=new Plumage();
            const int hz=100;
            const double radius=.245*PerchFurniture.Width;
            const double rim=PerchFurniture.Bottom+.221*PerchFurniture.Depth;
            foreach(double amount in new[]{1.0,20,39})
            foreach(int onset in new[]{37,200,1193}){
                var b=Fresh();b.Action=Act.Yiyor;b.Station=b.Target=Place.Yemlik;b.Duration=26;
                b.Bowl=new double[]{amount,0,0,0};b.Meal=Food.Pelet;
                var motion=new BirdMotion();home.Update(b,motion);
                int start=-1,dip=0,lastEntry=-1,lastExit=-1;
                SampleVisit below=new SampleVisit(),food=new SampleVisit(),plateau=new SampleVisit();
                var fine=new BillPauses();var coarse=new BillPauses();
                bool? priorFine=null,priorCoarse=null;
                for(int i=0;i<25*hz&&dip<6;i++){
                    double age=i/(double)hz;
                    b.Elapsed=(int)age;b.Time=onset+b.Elapsed;b.Fraction=age-b.Elapsed;
                    motion.Sample(b,onset+age,true);
                    var tip=FeedingPose.Tip(motion);
                    double x=tip.X-PerchFurniture.FoodX,z=tip.Z-PerchFurniture.DishZ;
                    bool inside=tip.Y<rim&&x*x+z*z<radius*radius;
                    model.PoseJaw(motion.Gape);
                    var pose=FeedingPose.HeadTransform(motion);pose.Append(FeedingPose.BodyTransform(motion));
                    bool touch=home.BillOverlap(model.Bill,pose);
                    // Independent of the visit, dip, and transfer clocks.
                    fine.Observe((i-1)/(double)hz,age,priorFine,touch,false);
                    priorFine=touch;
                    if(i%4==0){
                        coarse.Observe((i-4)/(double)hz,age,priorCoarse,touch,false);
                        priorCoarse=touch;
                    }
                    if(motion.Dip==0&&(inside||touch))throw new Exception("Overlap between model dips");
                    if(motion.Dip>0&&start<0)start=i;
                    if(start<0)continue;
                    below.Note(i,inside);food.Note(i,touch);plateau.Note(i,motion.Dip==1);
                    if(motion.Dip>0)continue;
                    rows.Add(new[]{amount,onset,++dip,start,i,below.Runs,below.Count,food.Runs,food.Count,
                        plateau.Count,below.Runs==1?below.First:-1,below.Runs==1?below.Exit:-1,
                        lastEntry>=0&&below.Runs==1?below.First-lastEntry:-1,
                        lastExit>=0&&below.Runs==1?below.First-lastExit:-1,
                        fine.Count,fine.Low,fine.High,fine.MinimumSpread,
                        coarse.Count,coarse.Low,coarse.High,coarse.MinimumSpread});
                    lastEntry=below.Runs==1?below.First:-1;lastExit=below.Runs==1?below.Exit:-1;
                    start=-1;below=food=plateau=new SampleVisit();
                }
                if(dip!=6||b.Eaten!=0||b.Bowl[0]!=amount)throw new Exception("Incomplete meal trace");
            }
            return rows.ToArray();
        }
        // Check the accounting only. No required rhythm or dwell time.
        static void MealWindowChecks(){
            var rows=MealWindowRows();
            int gaps=0;
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                if(r[3]>=r[4]||r[8]>r[4]-r[3]||r[9]>r[4]-r[3]||
                    r[5]==1&&(r[10]<r[3]||r[11]>r[4]||r[11]-r[10]!=r[6]))
                    throw new Exception("Inconsistent visit interval");
                for(int at=14;at<=18;at+=4){
                    if(r[at+1]>r[at+2]||r[at+3]<0||r[at]<2&&r[at+3]!=0||
                        r[2]>1&&(r[at]<rows[i-1][at]||r[at+3]<rows[i-1][at+3]))
                        throw new Exception("Inconsistent sensory interval");
                }
                if(r[2]==1||r[5]!=1||rows[i-1][5]!=1){
                    if(r[12]!=-1||r[13]!=-1)throw new Exception("Unobserved meal gap");
                }else{
                    if(r[12]!=r[13]+rows[i-1][6]||r[13]!=r[10]-rows[i-1][11])
                        throw new Exception("Inconsistent meal gap");
                    gaps++;
                }
            }
            Check(rows.Length==54&&gaps>0,"Kapta kalış ve sonraki girişe kadar geçen süre ayrı ölçülüyor, diziler birleştirilmiyor");
        }
    }
}
