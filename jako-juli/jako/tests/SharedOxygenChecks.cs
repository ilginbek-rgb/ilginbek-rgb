using System;
using System.Collections.Generic;
using Limits=Tunek.HeatWaterBalance.Limits;

namespace Tunek
{
    public static partial class Checks
    {
        static double?[][] SharedOxygenRows(double energy,double yieldMg,double latent){
            var rows=new List<double?[]>();
            var volume=new Limits(10,12);var zero=new Limits(0,0);
            var metabolic=new Limits(10*energy,12*energy);
            var gain=new Limits(10*yieldMg,12*yieldMg);
            foreach(var dry in new[]{new Limits(186.238,186.238),new Limits(200.8,200.8),new Limits(198,202)}){
                var heat=HeatWaterBalance.EvaporationByHeat(metabolic,zero,dry,zero,new Limits(latent,latent));
                var water=HeatWaterBalance.EvaporationByWater(gain,zero,zero);
                var separate=heat.Common(water).GetValueOrDefault();
                var common=HeatWaterBalance.SharedEvaporation(volume,dry,zero,energy,yieldMg,latent);
                rows.Add(new double?[]{volume.Low,volume.High,dry.Low,dry.High,separate.Low,separate.High,
                    common.HasValue?1:0,common.GetValueOrDefault().Low,common.GetValueOrDefault().High});
            }
            return rows.ToArray();
        }
        static void SharedOxygenChecks(){
            var rows=SharedOxygenRows(20.08,.528,2.427);
            Check(Near(rows[0][4].Value,6)&&Near(rows[0][5].Value,6.336)&&rows[0][6]==0&&
                rows[0][7]==null&&rows[0][8]==null,
                "Ayrı aralıkların kesişmesi ortak bir oksijen hacmi bulunduğunu tek başına göstermiyor");
            double factor=.528/(20.08-.528*2.427);
            Check(rows[1][6]==1&&Near(rows[1][7].Value,200.8*factor)&&rows[1][7]==rows[1][8]&&
                Near(rows[2][7].Value,198*factor)&&Near(rows[2][8].Value,202*factor),
                "Sabit veya aralıklı kuru ısı kaybında aynı oksijen hacmi enerji ve suyu birlikte sınırlıyor");
            var none=new Limits();var zero=new Limits(0,0);var one=new Limits(1,1);
            var two=new Limits(2,2);var oxygen=new Limits(1,3);
            var equal=HeatWaterBalance.SharedEvaporation(oxygen,zero,zero,2,1,2);
            var conflict=HeatWaterBalance.SharedEvaporation(oxygen,zero,one,2,1,2);
            var reversed=HeatWaterBalance.SharedEvaporation(oxygen,new Limits(-2,-2),zero,1,2,1);
            Check(equal.Value.Low==1&&equal.Value.High==3&&!conflict.HasValue&&
                reversed.Value.Low==4&&reversed.Value.High==4,
                "Eşit eğimler, ters sıralama ve çevreden ısı kazanımı doğru işleniyor");
            var free=HeatWaterBalance.SharedEvaporation(none,none,none,2,1,1);
            var fixedWater=HeatWaterBalance.SharedEvaporation(none,none,two,2,0,1);
            var upper=HeatWaterBalance.SharedEvaporation(new Limits(1,null),new Limits(null,2),
                new Limits(0,null),2,1,1);
            var point=HeatWaterBalance.SharedEvaporation(oxygen,two,zero,2,1,1);
            Check(free.Value.Low==0&&free.Value.High==null&&fixedWater.Value.Low==2&&fixedWater.Value.High==2&&
                upper.Value.Low==1&&!upper.Value.High.HasValue&&point.Value.Low==2&&point.Value.High==2,
                "Eksik sınırlar sıfıra çevrilmiyor, sıfır su verimi oksijenden bağımsız tutuluyor");
            Check(!HeatWaterBalance.SharedEvaporation(oxygen,zero,zero,2,1,1).HasValue&&
                !HeatWaterBalance.SharedEvaporation(zero,two,none,2,1,1).HasValue&&
                !HeatWaterBalance.SharedEvaporation(none,none,new Limits(-1,-1),2,0,1).HasValue,
                "Uyumsuz hacim veya negatif buharlaşma gerektiren veriler eleniyor");
            int recovered=0;
            foreach(double v in new[]{10.0,11,12}){
                double mg=v*.528,dry=v*20.08-2.427*mg;
                var fixedVolume=new Limits(v,v);
                var exact=HeatWaterBalance.SharedEvaporation(fixedVolume,new Limits(dry,dry),zero,20.08,.528,2.427);
                var shifted=HeatWaterBalance.SharedEvaporation(fixedVolume,new Limits(dry+1e-8,dry+1e-8),zero,20.08,.528,2.427);
                if(exact.HasValue&&Near(exact.Value.Low.Value,mg)&&exact.Value.Low==exact.Value.High&&!shifted.HasValue)
                    recovered++;
            }
            Check(recovered==3,"Ondalık katsayıların yuvarlaması tek çözümü silmiyor, ayrı sınırlar birleşmiyor");
            int rejected=0;
            foreach(Action bad in new Action[]{
                ()=>HeatWaterBalance.SharedEvaporation(new Limits(-1,1),zero,zero,1,1,1),
                ()=>HeatWaterBalance.SharedEvaporation(oxygen,zero,zero,0,1,1),
                ()=>HeatWaterBalance.SharedEvaporation(oxygen,zero,zero,1,-1,1),
                ()=>HeatWaterBalance.SharedEvaporation(oxygen,zero,zero,1,1,double.NaN),
                ()=>HeatWaterBalance.SharedEvaporation(oxygen,zero,zero,1,1,0)}){
                try{bad();}catch(ArgumentOutOfRangeException){rejected++;}
            }
            Check(rejected==5,"Negatif oksijen veya geçersiz dönüşüm katsayıları kabul edilmiyor");
            // Independent enumeration. All coefficients are integers and
            // all slope differences have magnitude at most four. The grid
            // resolves every vertex where two linear bounds can meet.
            int valid=0,empty=0;
            var random=new Random(412);
            for(int i=0;i<4000;i++){
                int a=random.Next(1,5),b=random.Next(5),v=random.Next(5),u=v+random.Next(6);
                int q=random.Next(-6,13),r=q+random.Next(6),w=random.Next(-8,8),z=w+random.Next(6);
                var result=HeatWaterBalance.SharedEvaporation(new Limits(v,u),new Limits(q,r),
                    new Limits(w,z),a,b,1);
                int first=int.MaxValue,last=-1;
                for(int k=12*v;k<=12*u;k++){
                    int lo=Math.Max(0,Math.Max(a*k-12*r,b*k+12*w)),hi=Math.Min(a*k-12*q,b*k+12*z);
                    if(lo<=hi){first=Math.Min(first,lo);last=Math.Max(last,hi);}
                }
                if(last<0){
                    if(result.HasValue)throw new Exception("Oxygen infeasible "+i);
                    empty++;
                }else{
                    if(!result.HasValue||!Near(result.Value.Low.Value,first/12.0)||!Near(result.Value.High.Value,last/12.0))
                        throw new Exception("Oxygen projection "+i);
                    valid++;
                }
            }
            Check(valid>500&&empty>500&&valid+empty==4000,
                "Dört bin yapay dengede ortak oksijen sınırları bağımsız tam sayı taramasıyla eşleşiyor");
        }
    }
}
