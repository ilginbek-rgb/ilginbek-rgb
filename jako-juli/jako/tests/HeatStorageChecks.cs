using System;

namespace Tunek
{
    public static partial class Checks
    {
        static double?[][] HeatStorageRows(double capacity){
            var blank=new HeatWaterBalance();
            var a=blank.Add(12.5,FluxA());
            var b=blank.Add(7.5,FluxB());
            var together=a.Add(7.5,FluxB());
            // Reducing dry heat loss and raising evaporation can leave
            // stored heat unchanged while water loss increases.
            var changed=FluxA();
            changed.DryOutW-=12;
            changed.EvaporationMgPerSec+=5;
            var alternate=blank.Add(12.5,changed);
            changed.DryOutW=null;
            var partial=blank.Add(12.5,changed);
            var results=new[]{a,b,together,alternate,partial};
            var rows=new double?[results.Length][];
            for(int i=0;i<results.Length;i++){
                var h=results[i];
                rows[i]=new double?[]{h.Seconds,h.StoredJ,h.MeanChangeK(capacity),h.WaterChangeMg,h.EvaporativeJ};
            }
            return rows;
        }
        static void HeatStorageChecks(){
            var rows=HeatStorageRows(3350);
            Check(rows[0][1]==262.5&&Math.Abs(rows[1][1].Value+21)<=Math.Pow(2,-47)&&rows[2][1]==241.5&&
                Math.Abs(rows[0][2].Value+rows[1][2].Value-rows[2][2].Value)<1e-12&&
                Math.Abs(rows[2][2].Value-.072089552238806)<1e-12&&rows[2][3]==-15.75,
                "Sabit özgül ısıda ısı artışı ve azalışı birikiyor, net su değişimi ayrı kalıyor");
            Check(rows[0][2]==rows[3][2]&&rows[0][3]==-56.25&&rows[3][3]==-118.75&&
                rows[3][4]==300&&rows[4][3]==-118.75&&rows[4][1]==null&&rows[4][2]==null,
                "Aynı ortalama sıcaklık değişimine farklı su kayıpları eşlik edebiliyor");
            var sample=new HeatWaterBalance().Add(12.5,FluxA());
            Check(sample.MeanChangeK(null)==null&&HeatWaterBalance.HeatPerKg(null,3350)==null&&
                HeatWaterBalance.HeatPerKg(0,null)==null&&HeatWaterBalance.HeatPerKg(0,3350)==0&&
                new HeatWaterBalance().MeanChangeK(3350)==0,
                "Bilinmeyen özgül ısı, eksik girdi ve bilinen sıfır ısı akışı birbirinden ayrılıyor");
            Check(HeatWaterBalance.HeatPerKg(.5,3350)==1675&&HeatWaterBalance.HeatPerKg(-.5,3350)==-1675&&
                sample.MeanChangeK(6700)==sample.MeanChangeK(3350)/2&&
                HeatWaterBalance.HeatPerKg(sample.MeanChangeK(3350),3350)==sample.StoredJ,
                "Birim dönüşümünde işaret korunuyor, varsayılan katsayı enerji dengesini değiştirmiyor");
            int failed=0;
            foreach(double bad in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity,-1,0}){
                try{sample.MeanChangeK(bad);}catch(ArgumentOutOfRangeException){failed++;}
                try{HeatWaterBalance.HeatPerKg(1,bad);}catch(ArgumentOutOfRangeException){failed++;}
            }
            try{sample.MeanChangeK(double.Epsilon);}catch(OverflowException){failed++;}
            try{HeatWaterBalance.HeatPerKg(double.MaxValue,2);}catch(OverflowException){failed++;}
            try{HeatWaterBalance.HeatPerKg(double.PositiveInfinity,null);}catch(ArgumentOutOfRangeException){failed++;}
            Check(failed==13,"Geçersiz özgül ısı ve taşan dönüşümler reddediliyor");
        }
    }
}
