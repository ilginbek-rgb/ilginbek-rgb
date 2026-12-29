using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        static BodyFlux WaterSources(double? protein,double? lipid,double? carbohydrate){
            var flux=FluxA();
            flux.GainMgPerSec=null;
            flux.DrinkingMgPerSec=.30;
            flux.FoodWaterMgPerSec=.10;
            // Synthetic mass rates in mg/(s kg). Yields are explicit inputs.
            flux.MetabolicWaterMgPerSec=HeatWaterBalance.WaterFromSubstrate(.10,protein)+
                HeatWaterBalance.WaterFromSubstrate(.20,lipid)+
                HeatWaterBalance.WaterFromSubstrate(.50,carbohydrate);
            return flux;
        }
        static double?[][] WaterSourceRows(double protein,double lipid,double carbohydrate){
            var empty=new HeatWaterBalance();
            var split=WaterSources(protein,lipid,carbohydrate);
            var zero=split;zero.DrinkingMgPerSec=0;
            var missing=split;missing.DrinkingMgPerSec=null;
            var unknown=WaterSources(protein,null,carbohydrate);
            var total=FluxA();
            total.GainMgPerSec=split.DrinkingMgPerSec+split.FoodWaterMgPerSec+split.MetabolicWaterMgPerSec;
            var rows=new double?[5][];
            int i=0;
            foreach(var flux in new[]{split,zero,missing,unknown,total}){
                var x=empty.Add(12.5,flux);
                rows[i++]=new double?[]{x.DrinkingMg,x.FoodWaterMg,x.MetabolicWaterMg,x.GainMg,x.WaterChangeMg,
                    x.MetabolicJ,x.StoredJ,x.EvaporativeJ};
            }
            return rows;
        }
        static BodyFlux OxygenLosses(double latent){
            return new BodyFlux{WorkOutW=0,DryOutW=12,EvaporationMgPerSec=.8,
                LatentJPerMg=latent,OtherLossMgPerSec=0,DrinkingMgPerSec=0,FoodWaterMgPerSec=0};
        }
        static double?[][] OxygenRows(double energy,double yieldMg,double latent){
            var empty=new HeatWaterBalance();
            var loss=OxygenLosses(latent);
            var unmeasured=loss;unmeasured.EvaporationMgPerSec=null;
            var rows=new List<double?[]>();
            foreach(var r in new[]{
                empty.AddOxygen(12.5,loss,.8,energy,yieldMg),
                empty.AddOxygen(12.5,loss,.4,energy,yieldMg),
                empty.AddOxygen(12.5,loss,null,energy,yieldMg),
                empty.AddOxygen(12.5,loss,.8,null,yieldMg),
                empty.AddOxygen(12.5,loss,.8,energy,null),
                empty.AddOxygen(12.5,unmeasured,.8,energy,yieldMg),
                empty.AddOxygen(5,loss,.8,energy,yieldMg).AddOxygen(7.5,loss,.4,energy,yieldMg)
            })rows.Add(new double?[]{r.MetabolicJ,r.MetabolicWaterMg,r.EvaporatedMg,r.EvaporativeJ,r.StoredJ,r.WaterChangeMg});
            return rows.ToArray();
        }
        static void OxygenChecks(){
            var rows=OxygenRows(20.08,.528,2.427);
            var a=rows[0];var b=rows[1];var c=rows[6];
            Check(Near(a[0].Value,200.8)&&Near(a[1].Value,5.28)&&a[2]==10&&Near(a[3].Value,24.27)&&
                Near(a[4].Value,26.53)&&Near(a[5].Value,-4.72),"Aynı oksijen hesabı hem enerji hem su üretimini besliyor");
            Check(Near(b[0].Value,100.4)&&Near(b[1].Value,2.64)&&Near(b[4].Value,-73.87)&&Near(b[5].Value,-7.36)&&
                b[2]==a[2]&&b[3]==a[3],"Oksijen yarıya indiğinde ayrı ölçülen buharlaşma değişmiyor");
            Check(Near(c[0].Value,140.56)&&Near(c[1].Value,3.696)&&Near(c[4].Value,-33.71)&&Near(c[5].Value,-6.304),
                "İki aralığın katkısı süreleriyle orantılı toplanıyor");
            Check(rows[2][4]==null&&rows[2][5]==null&&rows[2][2]==10&&rows[3][4]==null&&rows[3][5]==a[5]&&
                rows[4][4]==a[4]&&rows[4][5]==null&&rows[5][4]==null&&rows[5][5]==null&&
                rows[5][0]==a[0]&&rows[5][1]==a[1],"Oksijen, katsayı veya buharlaşma eksikse yalnız buna bağlı toplam belirsiz");
            var empty=new HeatWaterBalance();var loss=OxygenLosses(2.427);
            var zero=empty.AddOxygen(1,loss,0,null,null);
            Check(zero.MetabolicJ==0&&zero.MetabolicWaterMg==0&&zero.EvaporatedMg==.8,
                "Sıfır oksijenli hesapta yalnız bu yoldan üretim sıfır");
            int errors=0;
            foreach(var bad in new[]{-1.0,double.NaN,double.NegativeInfinity,double.PositiveInfinity}){
                try{empty.AddOxygen(1,loss,bad,20.08,.528);}catch(ArgumentOutOfRangeException){errors++;}
                try{empty.AddOxygen(1,loss,0,bad,.528);}catch(ArgumentOutOfRangeException){errors++;}
                try{empty.AddOxygen(1,loss,0,20.08,bad);}catch(ArgumentOutOfRangeException){errors++;}
            }
            foreach(var d in new[]{new BodyFlux{GainMgPerSec=0},new BodyFlux{MetabolicW=0},
                new BodyFlux{MetabolicWaterMgPerSec=0}}){
                try{empty.AddOxygen(1,d,.8,20.08,.528);}catch(ArgumentException){errors++;}
            }
            try{empty.AddOxygen(1,loss,.8,0,.528);}catch(ArgumentOutOfRangeException){errors++;}
            try{empty.AddOxygen(1,loss,double.MaxValue,2,.528);}catch(OverflowException){errors++;}
            Check(errors==17&&loss.MetabolicW==null&&loss.MetabolicWaterMgPerSec==null,
                "İkinci üretim kaynağı, taşma ve geçersiz katsayılar reddediliyor");
        }
        static void MetabolicWaterChecks(){
            OxygenChecks();
            var rows=WaterSourceRows(.40,1.07,.56);
            Check(rows[0][0]==3.75&&rows[0][1]==1.25&&Near(rows[0][2].Value,6.675)&&
                Near(rows[0][3].Value,11.675)&&Near(rows[0][4].Value,-58.325)&&
                rows[0][5]==1000&&rows[0][6]==262.5&&rows[0][7]==150,
                "İçilen su, besindeki nem ve metabolik su ayrı ayrı bir kez hesaba giriyor");
            Check(Near(rows[1][4].Value,-62.075)&&rows[2][4]==null&&rows[2][0]==null&&
                rows[2][2]==rows[1][2]&&rows[2][6]==rows[1][6]&&rows[3][2]==null&&
                rows[3][4]==null&&rows[3][0]==3.75&&rows[3][6]==262.5,
                "Ölçülen sıfır ile eksik su girdisi ayrılıyor, ısı dengesi korunuyor");
            Check(rows[4][0]==null&&rows[4][1]==null&&rows[4][2]==null&&
                Near(rows[4][4].Value,rows[0][4].Value)&&rows[4][5]==rows[0][5],
                "Toplam su girdisi bilindiğinde bileşenler geriye doğru uydurulmuyor");
            var a=WaterSources(.4,1.07,.56);
            var prior=new HeatWaterBalance().Add(12.5,a);
            var both=prior.Add(7.5,FluxB());
            Check(both.DrinkingMg==null&&both.MetabolicWaterMg==null&&both.FoodWaterMg==null&&
                Near(both.GainMg.Value,124.175)&&Near(both.WaterChangeMg.Value,-17.825)&&both.StoredJ==241.5,
                "Aralıklar arasında parçalı girdiden toplama geçişte toplam denge korunuyor");
            var knownZero=new HeatWaterBalance().Add(1,new BodyFlux{GainMgPerSec=0});
            Check(knownZero.DrinkingMg==0&&knownZero.MetabolicWaterMg==0&&knownZero.FoodWaterMg==0&&
                HeatWaterBalance.WaterFromSubstrate(0,null)==0&&HeatWaterBalance.WaterFromSubstrate(null,.5)==null,
                "Bilinen sıfır su ve sıfır tüketim belirsiz miktardan ayrılıyor");
            int failed=0;
            foreach(double bad in new[]{-1.0,double.NaN,double.PositiveInfinity}){
                try{HeatWaterBalance.WaterFromSubstrate(0,bad);}catch(ArgumentOutOfRangeException){failed++;}
                try{HeatWaterBalance.WaterFromSubstrate(bad,null);}catch(ArgumentOutOfRangeException){failed++;}
                try{prior.Add(1,new BodyFlux{FoodWaterMgPerSec=bad});}catch(ArgumentOutOfRangeException){failed++;}
                try{prior.Add(1,new BodyFlux{DrinkingMgPerSec=bad});}catch(ArgumentOutOfRangeException){failed++;}
                try{prior.Add(1,new BodyFlux{MetabolicWaterMgPerSec=bad});}catch(ArgumentOutOfRangeException){failed++;}
            }
            try{HeatWaterBalance.WaterFromSubstrate(double.MaxValue,2);}catch(OverflowException){failed++;}
            a.GainMgPerSec=0;
            try{prior.Add(1,a);}catch(ArgumentException){failed++;}
            Check(failed==17&&Near(prior.GainMg.Value,11.675),
                "Geçersiz hız, taşma ve suyun iki kez eklenmesi önceki toplamları bozmadan reddediliyor");
        }
    }
}
