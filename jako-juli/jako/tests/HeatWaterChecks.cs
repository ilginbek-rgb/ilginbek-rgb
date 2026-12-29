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
        static void HeatWaterChecks(){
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
