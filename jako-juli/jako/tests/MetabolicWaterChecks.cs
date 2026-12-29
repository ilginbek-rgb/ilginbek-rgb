using System;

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
        static void MetabolicWaterChecks(){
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
