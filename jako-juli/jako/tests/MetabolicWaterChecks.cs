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
        static double?[][] BalanceOrderRows(double energy,double yieldMg,double latent){
            var empty=new HeatWaterBalance();
            var a=OxygenLosses(latent);var b=a;b.DrinkingMgPerSec=.8;
            var first=empty.AddOxygen(12.5,a,.8,energy,yieldMg);
            var second=empty.AddOxygen(12.5,b,.4,energy,yieldMg);
            var rows=new List<double?[]>();
            foreach(var r in new[]{first,first.AddOxygen(12.5,b,.4,energy,yieldMg),
                second,second.AddOxygen(12.5,a,.8,energy,yieldMg)})
                rows.Add(new double?[]{r.Seconds,r.MetabolicJ,r.StoredJ,r.PeakStoredJ,r.PeakStoredAt,
                    r.WaterChangeMg,r.LowWaterMg,r.LowWaterAt});
            return rows.ToArray();
        }
        // A and C have the same rates for different lengths. B reverses
        // both net rates. These exact numbers exercise the integration only.
        static HeatWaterBalance IntegrateBalance(int[] signedTimes,int steps){
            var total=new HeatWaterBalance();
            foreach(int s in signedTimes){
                var flux=new BodyFlux{MetabolicW=10,WorkOutW=1,DryOutW=s>0?2:8,
                    EvaporationMgPerSec=2,LatentJPerMg=2,OtherLossMgPerSec=0,GainMgPerSec=s>0?0:4};
                for(int i=0;i<steps;i++)total=total.Add(Math.Abs(s)/(double)steps,flux);
            }
            return total;
        }
        static double?[][] BalanceAreaRows(){
            var rows=new List<double?[]>();
            foreach(var sequence in new[]{new[]{4,-6,2},new[]{4,2,-6},new[]{-6,4,2},new[]{-6,2,4},
                new[]{2,4,-6},new[]{2,-6,4},new[]{4,-2,2,-4},new[]{4,-1,1,-1,1,-4}}){
                var h=IntegrateBalance(sequence,1);
                rows.Add(new[]{h.StoredJ,h.WaterChangeMg,h.PeakStoredJ,h.LowWaterMg,h.HeatAreaJs,h.WaterAreaMgs,h.JointSeconds});
            }
            return rows.ToArray();
        }
        // Synthetic oxygen factors and piecewise constant rates. Drive both
        // balances from one evaporation rate, varying dry loss and intake.
        static double?[][] OverlapRows(){
            int[] wide={0,2,4,6,4,2,0,0,0},early={0,2,4,2,0,0,0,0,0},late={0,0,2,4,2,0,0,0,0};
            var rows=new List<double?[]>();
            foreach(bool swap in new[]{false,true}){
                foreach(int[] narrow in new[]{early,late}){
                    var heat=swap?narrow:wide;
                    var deficit=swap?wide:narrow;
                    var x=new HeatWaterBalance();
                    for(int i=1;i<heat.Length;i++){
                        var flow=new BodyFlux{WorkOutW=1,DryOutW=3-(heat[i]-heat[i-1]),
                            EvaporationMgPerSec=3,LatentJPerMg=2,DrinkingMgPerSec=2.5-(deficit[i]-deficit[i-1]),
                            OtherLossMgPerSec=0,FoodWaterMgPerSec=0};
                        x=x.AddOxygen(1,flow,.5,20,1);
                        if(x.StoredJ!=heat[i]||x.WaterChangeMg!=-deficit[i])
                            throw new Exception("Interval balance mismatch");
                    }
                    rows.Add(new[]{x.MetabolicJ,x.EvaporatedMg,x.HeatAreaJs,x.WaterAreaMgs,
                        x.JointSeconds,x.JointHeatAreaJs,x.JointWaterAreaMgs});
                }
            }
            return rows.ToArray();
        }
        static void OverlapChecks(){
            var rows=OverlapRows();
            for(int i=0;i<4;i++){
                var r=rows[i];
                int common=i%2==0?14:16;
                Check(r[0]==80&&r[1]==24&&r[2]==(i<2?18:8)&&r[3]==(i<2?8:18)&&
                    r[4]==4&&r[5]==(i<2?common:8)&&r[6]==(i<2?8:common),
                    "Aynı süre içinde ısı ve su açığının ayrı alanları hesaplanıyor, dizi "+(i+1));
            }
        }
        static void BalanceAreaChecks(){
            OverlapChecks();
            JointRunChecks();
            BalancedExposureChecks();
            FlightWorkChecks();
            var expected=new[]{48,108,0,0,108,12,84,90};
            var times=new[]{8,12,0,0,12,4,12,12};
            var rows=BalanceAreaRows();
            for(int i=0;i<rows.Length;i++){
                var r=rows[i];
                if(r[0]!=0||r[1]!=0||!Near(r[4].Value,expected[i])||
                    !Near(r[5].Value,expected[i]*2/3.0)||!Near(r[6].Value,times[i]))
                    throw new Exception("Crossing in interval "+i);
            }
            Check(rows[6][2]==rows[7][2]&&rows[6][3]==rows[7][3]&&rows[6][4]!=rows[7][4],
                "Aynı son ve uç değerlerle bile baz üstündeki ısı ve su açığı alanları ayrılıyor");
            var sliced=IntegrateBalance(new[]{4,-6,2},16);
            Check(sliced.HeatAreaJs==48&&sliced.WaterAreaMgs==32&&sliced.JointSeconds==8,
                "Doğrusal kesişim, aralıklar bölününce süreyi ve alanları koruyor");
            var zero=new BodyFlux{MetabolicW=0,DryOutW=0,WorkOutW=0,EvaporationMgPerSec=0,
                OtherLossMgPerSec=0,GainMgPerSec=0};
            var a=zero;a.DryOutW=1;a.OtherLossMgPerSec=3;
            var b=zero;b.MetabolicW=1;b.GainMgPerSec=1;
            var split=new HeatWaterBalance().Add(2,zero).Add(1,a).Add(4,b);
            Check(split.JointSeconds==2&&Near(split.HeatAreaJs.Value,4.5)&&Near(split.WaterAreaMgs.Value,6),
                "Ayrı işaret geçişlerinde yalnız örtüşen iki saniye sayılıyor");
            Check(split.JointHeatAreaJs==2&&split.JointWaterAreaMgs==2,
                "İki uçta birlikte pozitif olmayan bakiyelerin aradaki ortak alanı bulunuyor");
            var slicedSplit=new HeatWaterBalance().Add(2,zero).Add(1,a);
            for(int i=0;i<32;i++)slicedSplit=slicedSplit.Add(.125,b);
            Check(slicedSplit.JointHeatAreaJs==split.JointHeatAreaJs&&
                slicedSplit.JointWaterAreaMgs==split.JointWaterAreaMgs,
                "İki işaret geçişini içeren aralığı bölmek ortak alanları değiştirmiyor");
            var plateau=split.Add(3,zero);
            Check(plateau.JointSeconds==2&&plateau.JointHeatAreaJs==2&&plateau.JointWaterAreaMgs==2&&
                Near(plateau.HeatAreaJs.Value,13.5)&&Near(plateau.WaterAreaMgs.Value,6),
                "Sabit pozitif ısı bakiyesi alan kazandırıyor, su açığı kapandıktan sonra ortak süre uzamıyor");
            var u=a;u.WorkOutW=null;
            var v=a;v.GainMgPerSec=null;
            var heat=new HeatWaterBalance().Add(1,u).Add(4,b);
            var water=new HeatWaterBalance().Add(1,v).Add(4,b);
            Check(heat.JointHeatAreaJs==null&&heat.JointWaterAreaMgs==null&&
                water.JointHeatAreaJs==null&&water.JointWaterAreaMgs==null&&
                heat.HeatAreaJs==null&&heat.JointSeconds==null&&heat.WaterAreaMgs==6&&
                water.WaterAreaMgs==null&&water.JointSeconds==null&&water.HeatAreaJs==4.5,
                "Eksik ölçüm yalnız ilgili alanı ve birlikte geçen süreyi belirsiz kılıyor");
        }
        static void BalanceOrderChecks(){
            BalanceAreaChecks();
            var rows=BalanceOrderRows(20.08,.528,2.427);
            var ab=rows[1];var ba=rows[3];
            Check(ab[1]==ba[1]&&Near(ab[2].Value,-47.34)&&ab[2]==ba[2]&&
                Near(ab[5].Value,-2.08)&&ab[5]==ba[5],"Aynı iki akışın sırası değişse de son enerji, ısı ve su dengeleri aynı");
            Check(Near(ab[3].Value,26.53)&&ab[4]==12.5&&Near(ab[6].Value,-4.72)&&ab[7]==12.5&&
                ba[3]==0&&ba[4]==0&&Near(ba[6].Value,-2.08)&&ba[7]==25,
                "İlk aralıkta biriken ısı ve su kaybı son toplamlardan ayrı izleniyor");
            var a=OxygenLosses(2.427);var b=a;b.DrinkingMgPerSec=.8;
            var empty=new HeatWaterBalance();
            var divided=empty;
            for(int i=0;i<50;i++)divided=divided.AddOxygen(.5,i<25?a:b,i<25?.8:.4,20.08,.528);
            Check(Near(divided.PeakStoredJ.Value,ab[3].Value)&&divided.PeakStoredAt==ab[4]&&
                Near(divided.LowWaterMg.Value,ab[6].Value)&&divided.LowWaterAt==ab[7],
                "Sabit akışı elli aralığa bölmek uç değerleri ve zamanlarını değiştirmiyor");
            var idle=new BodyFlux{MetabolicW=0,DryOutW=0,WorkOutW=0,EvaporationMgPerSec=0,
                OtherLossMgPerSec=0,GainMgPerSec=0};
            var plateau=empty.AddOxygen(12.5,a,.8,20.08,.528).Add(3,idle);
            Check(plateau.PeakStoredAt==12.5&&plateau.LowWaterAt==12.5,"Sabit dönemde uç değerin ilk anı korunuyor");
            var heat=a;heat.DryOutW=null;
            var water=a;water.FoodWaterMgPerSec=null;
            var gap1=plateau.AddOxygen(2,heat,.8,20.08,.528).Add(1,idle);
            var gap2=plateau.AddOxygen(2,water,.8,20.08,.528).Add(1,idle);
            Check(gap1.PeakStoredJ==null&&gap1.PeakStoredAt==null&&gap1.LowWaterAt==17.5&&
                gap2.LowWaterMg==null&&gap2.LowWaterAt==null&&gap2.PeakStoredAt==17.5,
                "Ölçümü eksik dengede eski uç değer kullanılmıyor, diğer denge korunuyor");
        }
        static void OxygenChecks(){
            BalanceOrderChecks();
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
