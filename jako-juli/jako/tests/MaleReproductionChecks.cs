using System;
using System.IO;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird MaleAtYears(double years)
        {
            var b=Fresh();
            b.Sex=BirdSex.Male;
            b.Time=(years-1)*365.25*86400;
            b.Water=26;
            b.Energy=130;
            return b;
        }

        static void MaleReproductionChecks(string dir)
        {
            VentGeometryChecks(Path.Combine(dir,"habitat"));
            VentContactChecks();
            var young=MaleAtYears(2.9);
            Life.Advance(young,1);
            Check(young.Reproduction.Sampled&&ReproductiveState.Maturation(young)==0&&
                young.Reproduction.GonadalActivity==0&&young.Reproduction.Motivation(young)==0,
                "Genç erkek normal yaşam adımında beden durumunu örnekliyor, üreme etkinliği sıfır");

            var adult=MaleAtYears(7);
            var other=MaleAtYears(7);other.Id="5ba8a84cb1f34eee80a351c6ce3bcabe";
            Check(adult.Traits.MaturityMidYears!=other.Traits.MaturityMidYears&&
                adult.Reproduction.Motivation(adult)!=other.Reproduction.Motivation(other),
                "Aynı koşullardaki iki yetişkinin olgunlaşma geçmişi ve anlık motivasyonu bireye özgü");
            adult.Time=(adult.Traits.MaturityMidYears-1)*365.25*86400;
            Check(Near(ReproductiveState.Maturation(adult),.5)&&!adult.Adult&&adult.Stage=="Olgunlaşıyor",
                "Bireysel geçişin ortasında olgunlaşma endeksi 0,5 ve yaş görünümü olgunlaşıyor");
            adult.Time=(7-1)*365.25*86400;
            int seed=adult.Seed;
            var memory=new PlumageMemory{Attachment=.8};
            double calm=memory.PairInterest(adult,1);
            adult.Stress=1;
            Check(calm>0&&memory.PairInterest(adult,1)==0&&adult.Seed==seed,
                "Akut stres öğrenilmiş yakınlığın anlık ağırlığını azaltıyor, ölçüm seçim üretmiyor");
            adult.Stress=0;
            var circuit=new SocialCircuit{Initialized=true};
            circuit.Sensory[0]=.5;
            var active=circuit.Observe(adult,TrainingPartner(),1,0,null,calm);
            Check(active[0]>Math.Tanh(.5)&&circuit.Predict(SocialCircuit.Approach,active,memory,1)==0,
                "Fizyolojik girdi duyusal nöronun etkinliğini değiştiriyor, deneyimsiz çıkışta yaklaşma oluşturmuyor");
            circuit.Outcomes[0]=-.5;
            double negative=circuit.Predict(SocialCircuit.Approach,active,memory,1);
            circuit.Outcomes[0]=.5;
            Check(negative<0&&Near(-negative,circuit.Predict(SocialCircuit.Approach,active,memory,1)),
                "Aynı fizyoloji ve duyusal örüntüde yaklaşma beklentisinin yönünü çıkış sinapsı belirliyor");
            Check(memory.PairInterest(adult,0)==0&&ReproductiveState.Maturation(adult)==1&&adult.Adult,
                "Tam olgunlaşan erkeğin tanımadığı bir bireye öğrenilmiş yakınlığı yok");

            // Hold the model inputs fixed to isolate the integration time scales.
            double initial=adult.Reproduction.Motivation(adult);
            for(int i=0;i<86400;i++)adult.Reproduction.Tick(adult);
            double before=adult.Reproduction.GonadalActivity;
            Check(Near(before,1-Math.Exp(-1.0/7))&&adult.Reproduction.BodySupport==1,
                "Bir gün sabit beden koşulunda yedi günlük integratörün analitik sonucu elde edildi");
            Check(adult.Reproduction.Motivation(adult)>initial&&memory.PairInterest(adult,0)==0,
                "Yavaş fizyolojik yanıt motivasyonu etkiliyor, deneyimsiz kuşa yakınlık üretmiyor");
            adult.Reserve=0;
            for(int i=0;i<86400;i++)adult.Reproduction.Tick(adult);
            double depleted=adult.Reproduction.BodySupport;
            Check(Near(depleted,Math.Exp(-1))&&adult.Reproduction.GonadalActivity<1,
                "Depolar tükendiğinde beden desteği önceki günün izini taşıyor");
            adult.Reserve=370;adult.Reproduction.Tick(adult);
            Check(adult.Reproduction.BodySupport>depleted&&adult.Reproduction.BodySupport<.38,
                "Depolar geri geldiğinde beden durumu kademeli toparlanıyor");
            Console.WriteLine("Sabit girdiler, 1 simülasyon günü: gonad={0:F6}, depolar tükenince bir gün sonra beden={1:F6}",before,depleted);

            var store=new Store(dir);
            store.Save(adult);var same=Store.Read(store.FileName);
            Check(same.Reproduction.BodySupport==adult.Reproduction.BodySupport&&
                same.Reproduction.GonadalActivity==adult.Reproduction.GonadalActivity&&
                same.Traits.MaturityMidYears==adult.Traits.MaturityMidYears,
                "Kaydedilen beden geçmişi ve bireysel olgunlaşma eğrisi yeniden açılışta korunuyor");
            same.Paused=true;Life.AdvanceAway(same,120);
            Check(same.Reproduction.BodySupport==adult.Reproduction.BodySupport&&
                same.Reproduction.GonadalActivity==adult.Reproduction.GonadalActivity,
                "Duraklatılmış simülasyonda üreme saati de duruyor");
            var xml=XDocument.Load(store.FileName);
            xml.Root.Element("Reproduction").Element("BodySupport").Value="NaN";
            xml.Save(store.FileName);
            bool rejected=false;
            try{Store.Read(store.FileName);}catch(InvalidDataException){rejected=true;}
            Check(rejected,"Sonlu olmayan fizyoloji alanı kayıt doğrulamasından geçmiyor");
            xml.Root.Element("Reproduction").Remove();xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName);
            Check(legacy.Id==adult.Id&&!legacy.Reproduction.Sampled&&legacy.Reproduction.GonadalActivity==0,
                "Eski kayıtta geçmiş gonad etkinliği uydurulmadan aynı birey açılıyor");
            legacy.Vitals.Cause=Failure.Starvation;
            Life.Advance(legacy,120);
            Check(!legacy.Reproduction.Sampled&&legacy.Reproduction.Motivation(legacy)==0,
                "Yaşamı sona eren bireyde üreme etkinliği ilerlemiyor");
        }
    }
}
