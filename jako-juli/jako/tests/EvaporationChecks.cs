using System;

namespace Tunek
{
    public static partial class Checks
    {
        static double?[] RouteExample(double seconds,double skin,double respiratory,double latent){
            var flux=new BodyFlux{SkinMgPerSec=BodyFlux.FromMgPerGramHour(skin),
                RespiratoryMgPerSec=BodyFlux.FromMgPerGramHour(respiratory),LatentJPerMg=latent};
            var s=new HeatWaterBalance().Add(seconds,flux);
            return new double?[]{s.SkinMg,s.RespiratoryMg,s.EvaporatedMg,s.EvaporativeJ,s.StoredJ,s.WaterChangeMg};
        }
        static void EvaporationChecks(){
            var start=new HeatWaterBalance();
            var a=FluxA();
            var total=start.Add(12.5,a);
            a.EvaporationMgPerSec=null;
            a.SkinMgPerSec=2;
            a.RespiratoryMgPerSec=3;
            var parts=start.Add(12.5,a);
            Check(parts.SkinMg==25&&parts.RespiratoryMg==37.5&&parts.EvaporatedMg==total.EvaporatedMg&&
                parts.StoredJ==total.StoredJ&&parts.WaterChangeMg==total.WaterChangeMg,
                "Deriden ve solunumdan kaybedilen su toplamla aynı ısı ve su bilançosunu veriyor");
            var mixed=parts.Add(12.5,FluxA());
            Check(mixed.SkinMg==null&&mixed.RespiratoryMg==null&&mixed.EvaporatedMg==125&&mixed.StoredJ==525,
                "Sadece toplamı verilen aralık önceki deri oranını devralmıyor");
            a.LatentJPerMg=2;
            a.SkinMgPerSec=5;
            a.RespiratoryMgPerSec=0;
            var next=parts.Add(12.5,a);
            Check(next.SkinMg==87.5&&next.RespiratoryMg==37.5&&next.EvaporativeJ==275&&next.WaterChangeMg==-112.5,
                "Farklı oran ve katsayılarda her aralığın su ve ısı hesabı ayrı yapılıyor");
            a.RespiratoryMgPerSec=null;
            var partial=start.Add(12.5,a);
            Check(partial.SkinMg==62.5&&partial.RespiratoryMg==null&&partial.EvaporatedMg==null&&
                partial.WaterChangeMg==null&&partial.EvaporativeJ==null&&partial.StoredJ==null&&partial.MetabolicJ==1000,
                "Eksik solunum ölçümü deri kaybını ve metabolik enerjiyi silmiyor");
            a.LatentJPerMg=null;
            a.RespiratoryMgPerSec=0;
            var noHeat=start.Add(12.5,a);
            a.SkinMgPerSec=0;
            var zero=start.Add(12.5,a);
            var zeroTotal=start.Add(12.5,new BodyFlux{EvaporationMgPerSec=0});
            Check(noHeat.EvaporatedMg==62.5&&noHeat.EvaporativeJ==null&&zero.EvaporativeJ==0&&
                zeroTotal.SkinMg==0&&zeroTotal.RespiratoryMg==0,
                "Ölçülen sıfır kayıp bilinmeyen buharlaşma ısısından ayırt ediliyor");
            a.EvaporationMgPerSec=0;
            bool duplicate=false;
            try{start.Add(1,a);}catch(ArgumentException){duplicate=true;}
            a.EvaporationMgPerSec=null;
            int rejected=0;
            foreach(double bad in new[]{-1,double.PositiveInfinity,double.NaN}){
                a.RespiratoryMgPerSec=bad;a.SkinMgPerSec=0;
                try{start.Add(1,a);}catch(ArgumentOutOfRangeException){rejected++;}
                a.RespiratoryMgPerSec=0;a.SkinMgPerSec=bad;
                try{start.Add(1,a);}catch(ArgumentOutOfRangeException){rejected++;}
            }
            bool overflow=false;
            a.SkinMgPerSec=a.RespiratoryMgPerSec=double.MaxValue;
            try{start.Add(1,a);}catch(OverflowException){overflow=true;}
            Check(duplicate&&rejected==6&&overflow&&start.EvaporatedMg==0,
                "Çifte giriş, geçersiz hızlar ve toplam taşması önceki bilançoyu değiştirmeden reddediliyor");
            var cool=RouteExample(3600,7.8,8.3,2.4);
            var warm=RouteExample(3600,15,4.3,2.4);
            Check(Math.Abs(cool[2].Value-16100)<1e-8&&Math.Abs(warm[2].Value-19300)<1e-8&&
                Math.Abs(cool[3].Value-38640)<1e-8&&Math.Abs(warm[3].Value-46320)<1e-8&&warm[4]==null&&cool[5]==null,
                "İki karşılaştırma grubunda yayımlanan toplamlar ayrı ayrı doğrulanıyor");
        }
    }
}
