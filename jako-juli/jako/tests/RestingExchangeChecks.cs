using System;

namespace Tunek
{
    public static partial class Checks
    {
        static double?[] ExchangeRow(double seconds,double metabolic,double evaporative,double latent){
            var x=new RestingExchange(seconds,metabolic,evaporative,latent);
            return new double?[]{x.MetabolicJ,x.EvaporativeJ,x.EvaporatedMg,x.CoolingRatio};
        }
        static void RestingExchangeChecks(){
            var a=new RestingExchange(60,2.50,2.51,2.406);
            Check(a.MetabolicJ==150&&Math.Abs(a.EvaporativeJ-150.6)<1e-10&&
                Math.Abs(a.EvaporatedMg-62.5935162094763)<1e-10&&Math.Abs(a.CoolingRatio.Value-1.004)<1e-10,
                "Buharlaşma ile taşınan ısı metabolik enerjiyi aşabiliyor");
            var b=new RestingExchange(60,2.50,2.51,2.0);
            Check(b.MetabolicJ==a.MetabolicJ&&b.EvaporativeJ==a.EvaporativeJ&&b.EvaporatedMg>a.EvaporatedMg&&
                b.CoolingRatio==a.CoolingRatio,"Sabit güçte katsayı değişimi yalnızca hesaplanan su miktarını değiştiriyor");
            var zero=new RestingExchange(60,0,0,2.406);
            Check(zero.CoolingRatio==null&&zero.EvaporatedMg==0,
                "Sıfır enerji girişinde oran belirsiz, ölçülmüş sıfır kayıp geçerli");
            // Artificial mass for a dimensional round trip only.
            var example=new RestingExchange(30,3,1.2,2.4);
            var f=example.PerKg(.25);
            var perKg=new HeatWaterBalance().Add(30,f);
            Check(perKg.MetabolicJ==360&&perKg.EvaporativeJ==144&&perKg.EvaporatedMg==60&&
                perKg.StoredJ==null&&perKg.WaterChangeMg==null&&perKg.SkinMg==null&&perKg.RespiratoryMg==null,
                "Kütleye göre dönüşüm eksik ısı ve su akışlarını sıfır saymıyor");
            f.WorkOutW=0;f.DryOutW=-1;f.GainMgPerSec=1;f.OtherLossMgPerSec=.5;
            var known=new HeatWaterBalance().Add(30,f);
            // 30 * (13 - 2 * 2.4) can fall one binary64 step below 246.
            Check(Math.Abs(known.StoredJ.Value-246)<=Math.Pow(2,-45)&&known.WaterChangeMg==-45,
                "Tek aralıkta bilinen ek akışlar enerji ve su dengesini tamamlıyor");
            int invalid=0;
            foreach(double bad in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity,-1,0}){
                try{new RestingExchange(1,1,1,bad);}catch(ArgumentOutOfRangeException){invalid++;}
                try{new RestingExchange(bad,1,1,1);}catch(ArgumentOutOfRangeException){invalid++;}
                try{example.PerKg(bad);}catch(ArgumentOutOfRangeException){invalid++;}
            }
            try{new RestingExchange(1,1,-1,1);}catch(ArgumentOutOfRangeException){invalid++;}
            try{new RestingExchange(1,double.NaN,1,1);}catch(ArgumentOutOfRangeException){invalid++;}
            try{new RestingExchange(2,double.MaxValue,1,1);}catch(OverflowException){invalid++;}
            try{example.PerKg(double.Epsilon);}catch(OverflowException){invalid++;}
            Check(invalid==19,"Geçersiz katsayı, süre, kütle, güç ve sayısal taşma reddediliyor");
        }
    }
}
