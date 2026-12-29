using System;

namespace Tunek
{
    public static partial class Checks
    {
        static BodyFlux FluxA(){
            return new BodyFlux{MetabolicW=80,WorkOutW=14,DryOutW=33,
                EvaporationMgPerSec=5,OtherLossMgPerSec=.6,GainMgPerSec=1.1,LatentJPerMg=2.4};
        }
        static BodyFlux FluxB(){
            return new BodyFlux{MetabolicW=16,WorkOutW=0,DryOutW=-4,
                EvaporationMgPerSec=9.5,OtherLossMgPerSec=.1,GainMgPerSec=15,LatentJPerMg=2.4};
        }
        // Measurements are independent intervals. The extra synthetic rows
        // exercise all terms. No other species or time window fills a gap.
        static double?[] HeatTerms(HeatWaterBalance s){
            return new double?[]{s.Seconds,s.MetabolicJ,s.WorkOutJ,s.DryOutJ,s.EvaporativeJ,s.StoredJ,
                s.EvaporatedMg,s.OtherLossMg,s.GainMg,s.WaterChangeMg};
        }
        static double?[][] SyntheticBalances(){
            var start=new HeatWaterBalance();
            var first=start.Add(12.5,FluxA());
            return new[]{HeatTerms(first),HeatTerms(start.Add(7.5,FluxB())),HeatTerms(first.Add(7.5,FluxB()))};
        }
        static double?[] EvaporationExample(double seconds,double rate,double latent){
            var flux=new BodyFlux{EvaporationMgPerSec=BodyFlux.FromMgPerGramHour(rate),LatentJPerMg=latent};
            return HeatTerms(new HeatWaterBalance().Add(seconds,flux));
        }
        // Whole-bird daily examples. The mass sets the unit conversion
        // only. Power limits are independent assumptions, never inferred
        // from drinking or from the water fraction of collected excreta.
        static double?[][] HeatCeilingRows(double kg,double latent){
            if(!(kg>0)||double.IsInfinity(kg))throw new ArgumentOutOfRangeException("kg");
            double scale=86400/kg;
            var rows=new System.Collections.Generic.List<double?[]>();
            foreach(double? dry in new double?[]{null,0,1,1.5}){
                double? upper=HeatWaterBalance.EvaporationCeilingMg(2*scale,0,dry*scale,0,latent);
                rows.Add(new double?[]{2,dry,upper*kg/1000,null,null,null});
            }
            foreach(double grams in new[]{20.0,40.0}){
                double rate=grams*1000/86400;
                double watts=rate*latent;
                var forward=new HeatWaterBalance().Add(86400,new BodyFlux{MetabolicW=2/kg,WorkOutW=0,
                    DryOutW=(2-watts)/kg,EvaporationMgPerSec=rate/kg,LatentJPerMg=latent});
                rows.Add(new double?[]{2,null,null,forward.EvaporatedMg*kg/1000,
                    forward.EvaporativeJ/scale,forward.DryOutJ/scale});
            }
            return rows.ToArray();
        }
        static void HeatCeilingChecks(){
            var rows=HeatCeilingRows(.49,2.4);
            Check(rows[0][2]==null&&Near(rows[1][2].Value,72)&&Near(rows[2][2].Value,36)&&
                Near(rows[3][2].Value,18),"Isı sınırı kuru kayıp alt sınırına bağlı, bilinmeyen kayıp sıfır sayılmıyor");
            Check(Near(rows[4][3].Value,20)&&Near(rows[4][4].Value,5.0/9)&&Near(rows[4][5].Value,13.0/9)&&
                Near(rows[5][3].Value,40)&&Near(rows[5][4].Value,10.0/9)&&Near(rows[5][5].Value,8.0/9),
                "Aynı metabolik güç iki farklı buharlaşma miktarıyla dengelenebiliyor");
            var x=new HeatWaterBalance().Add(7.5,FluxB());
            var exact=HeatWaterBalance.EvaporationCeilingMg(x.MetabolicJ,x.WorkOutJ,x.DryOutJ,x.StoredJ,2.4);
            Check(Near(exact.Value,x.EvaporatedMg.Value)&&
                HeatWaterBalance.EvaporationCeilingMg(3,1,2,0,2)==0,
                "Kuru ısı kazanımı ve depolanan ısıdaki azalma ters hesapta korunuyor");
            Check(HeatWaterBalance.EvaporationCeilingMg(null,0,0,0,2)==null&&
                HeatWaterBalance.EvaporationCeilingMg(2,null,0,0,2)==null&&
                HeatWaterBalance.EvaporationCeilingMg(2,0,0,null,2)==null&&
                HeatWaterBalance.EvaporationCeilingMg(2,0,0,0,null)==null,
                "Eksik güç, iş, depolama veya dönüşüm bilgisiyle üst sınır verilmiyor");
            int invalid=0;
            try{HeatWaterBalance.EvaporationCeilingMg(2,1,2,0,2);}catch(ArgumentException){invalid++;}
            try{HeatWaterBalance.EvaporationCeilingMg(2,1,0,0,0);}catch(ArgumentOutOfRangeException){invalid++;}
            try{HeatWaterBalance.EvaporationCeilingMg(2,1,double.NaN,0,2);}catch(ArgumentOutOfRangeException){invalid++;}
            try{HeatWaterBalance.EvaporationCeilingMg(double.MaxValue,0,0,0,.1);}catch(OverflowException){invalid++;}
            Check(invalid==4,"Tutarsız, geçersiz veya taşan üst sınır sıfıra yuvarlanmadan reddediliyor");
        }
        static void HeatWaterChecks(){
            HeatCeilingChecks();
            var empty=new HeatWaterBalance();
            var a=FluxA();var b=FluxB();
            var first=empty.Add(12.5,a);
            var second=empty.Add(7.5,b);
            var both=first.Add(7.5,b);
            Check(first.StoredJ==262.5&&first.WaterChangeMg==-56.25&&
                second.StoredJ==-21&&second.WaterChangeMg==40.5&&empty.Seconds==0,
                "Sıcak çevreden ısı kazanımı ve su artışı işaretlerini koruyor");
            Check(both.Seconds==20&&both.MetabolicJ==1120&&both.WorkOutJ==175&&
                both.DryOutJ==382.5&&both.EvaporativeJ==321&&both.StoredJ==241.5&&
                both.GainMg==126.25&&both.OtherLossMg==8.25&&both.EvaporatedMg==133.75&&both.WaterChangeMg==-15.75,
                "Aynı buharlaşma miktarı hem ısı hem su hesabına bir kez giriyor");
            b.LatentJPerMg=2;
            var changed=first.Add(7.5,b);
            Check(changed.EvaporativeJ==292.5&&changed.StoredJ==270&&changed.WaterChangeMg==both.WaterChangeMg,
                "İkinci aralığın buharlaşma ısısı ilk aralığı yeniden hesaplamıyor");
            b=FluxB();
            var partition=empty;
            for(int i=0;i<2000;i++)partition=partition.Add(.01,i<1250?a:b);
            Check(Near(partition.StoredJ.Value,both.StoredJ.Value)&&Near(partition.WaterChangeMg.Value,both.WaterChangeMg.Value),
                "İki sabit akış 2000 parçaya ayrılınca ısı ve su dengesi korunuyor");

            var flight=empty.Add(1200,new BodyFlux{EvaporationMgPerSec=BodyFlux.FromMgPerGramHour(20.4),LatentJPerMg=2.4});
            Check(Near(flight.EvaporatedMg.Value,6800)&&Near(flight.EvaporativeJ.Value,16320)&&
                !flight.WaterChangeMg.HasValue&&!flight.StoredJ.HasValue,
                "Tek buharlaşma ölçümüyle net su veya toplam ısı değişimi uydurulmuyor");
            a.LatentJPerMg=null;
            var noCoefficient=empty.Add(12.5,a).Add(7.5,b);
            Check(!noCoefficient.StoredJ.HasValue&&!noCoefficient.EvaporativeJ.HasValue&&
                noCoefficient.WaterChangeMg==both.WaterChangeMg&&noCoefficient.MetabolicJ==both.MetabolicJ,
                "Kayıp katsayı, su ölçümünü silmiyor veya sonraki katsayıyla doldurulmuyor");
            a.EvaporationMgPerSec=0;a.GainMgPerSec=null;
            var dry=empty.Add(2,a);
            Check(dry.EvaporativeJ==0&&dry.StoredJ==66&&!dry.WaterChangeMg.HasValue,
                "Buharlaşmada ölçülen sıfır ile eksik su girdisi farklı");
            b.EvaporationMgPerSec=null;
            var missing=first.Add(2,b).Add(1,FluxA());
            Check(!missing.StoredJ.HasValue&&!missing.WaterChangeMg.HasValue&&missing.WorkOutJ==189,
                "Aradaki boşluk yalnızca ona bağlı toplamları belirsiz kılıyor");

            int rejected=0;
            foreach(var bad in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity,-.1,0}){
                try{first.Add(bad,FluxA());}catch(ArgumentOutOfRangeException){rejected++;}
                var wrong=FluxB();wrong.LatentJPerMg=bad;
                try{first.Add(3,wrong);}catch(ArgumentOutOfRangeException){rejected++;}
            }
            try{first.Add(1,new BodyFlux{EvaporationMgPerSec=-1});}catch(ArgumentOutOfRangeException){rejected++;}
            try{first.Add(3,new BodyFlux{DryOutW=double.MaxValue});}catch(OverflowException){rejected++;}
            Check(rejected==12&&first.Seconds==12.5&&first.StoredJ==262.5,
                "Geçersiz akış, süre ve taşma önceki dengeyi değiştirmiyor");
        }
    }
}
