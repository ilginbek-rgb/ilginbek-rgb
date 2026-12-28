using System;
using System.IO;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void SleepCircuitChecks(string folder)
        {
            var cell=new SleepNeuron();
            cell.Integrate(.8);
            Check(cell.Spikes==0&&cell.Voltage>.79,"Eşik altı akım zarı yüklüyor, atım oluşturmuyor");
            cell.Integrate(1.5);
            Check(cell.Spikes>0&&cell.RateHz>0&&cell.Voltage<=1,"Eşik üstü akım atım ve aşağı akımda sinaptik iz oluşturuyor");

            var waking=new SleepCircuit();var sleeping=new SleepCircuit();
            for(int t=0;t<120;t++){
                waking.StepCells(.8,1.5);sleeping.StepCells(1.5,.8);
            }
            Check(waking.Pressure>.45&&sleeping.Pressure<.45,
                "Aynı başlangıç basıncında uyanıklık atımları basıncı artırıyor, uyku atımları azaltıyor");

            var intact=new SleepCircuit();
            var disconnected=new SleepCircuit{SleepToWake=0,WakeToSleep=0};
            intact.SleepCell.RateHz=disconnected.SleepCell.RateHz=27;
            for(int t=0;t<45;t++){
                intact.StepCells(1.5,1.5);
                disconnected.StepCells(1.5,1.5);
            }
            Check(intact.WakeCell.Spikes==0&&intact.SleepCell.Spikes>0&&disconnected.WakeCell.Spikes>0&&
                Math.Abs(disconnected.SleepCell.RateHz-disconnected.WakeCell.RateHz)<1e-6,
                "Aynı akım ve başlangıçta yalnız inhibitör sinapslar ayrılınca karşı hücrenin baskılanması kayboluyor");
            Console.WriteLine("Son saniyede uyku/uyanıklık atımları: bağlı {0}/{1}, bağlantısız {2}/{3}",
                intact.SleepCell.Spikes,intact.WakeCell.Spikes,disconnected.SleepCell.Spikes,disconnected.WakeCell.Spikes);

            var connectedBird=Fresh();var lesionBird=Fresh();
            foreach(var b in new[]{connectedBird,lesionBird}){
                b.Mind.Sleep.Started=true;b.Mind.Sleep.Phase=Math.Acos(.2);b.Mind.Sleep.Pressure=.57;
                b.Mind.Sleep.SleepCell.RateHz=27;b.Action=Act.Uyuyor;b.Elapsed=b.Duration=0;
            }
            lesionBird.Mind.Sleep.SleepToWake=0;
            Life.Advance(connectedBird,12);Life.Advance(lesionBird,12);
            Check(connectedBird.Action==Act.Uyuyor&&lesionBird.Action!=Act.Uyuyor&&
                connectedBird.Hour==lesionBird.Hour,"Eş saat, beden ve başlangıçta tek inhibitör bağlantının kesilmesi uyanma sonucunu değiştiriyor");

            var bird=Fresh();bird.DayOffset=3600;bird.Energy=140;bird.Water=28;
            var station=bird.Station;
            Life.Advance(bird,60);
            Check(bird.Mind.Sleep.SleepDominant&&bird.Action==Act.Uyuyor&&bird.Duration==0&&bird.Station==station,
                "Uyku baskınlığı tünekteki bedene yansıyor, yol hedefi veya süre atanmıyor");
            Life.Advance(bird,170);
            Check(bird.Action==Act.Uyuyor&&bird.Elapsed==0&&bird.Duration==0,
                "Yüz saniye geçmiş olsa da uyanıklık devresi baskınlaşmadan kuş uyanmıyor");

            var store=new Store(folder);
            store.Save(bird);var same=Store.Read(store.FileName);
            Life.Advance(bird,47);Life.Advance(same,47);
            Check(same.Action==bird.Action&&same.Mind.Sleep.Phase==bird.Mind.Sleep.Phase&&
                same.Mind.Sleep.WakeCell.Voltage==bird.Mind.Sleep.WakeCell.Voltage&&
                same.Mind.Sleep.SleepCell.RateHz==bird.Mind.Sleep.SleepCell.RateHz,
                "Uyurken kayıt dönüşü zar gerilimini, sinaptik izi ve fazı koruyor");
            var rested=bird.Mind.Sleep.Pressure;
            bird.Paused=true;Life.AdvanceAway(bird,1000);
            Check(bird.Mind.Sleep.Pressure==rested,"Duraklatılan kayıtta nöronlar ve uyku basıncı ilerlemiyor");
            same.Water=0;same.GutWater=0;same.WaterBowl=30;
            Life.Advance(same,80);
            Check(same.Drunk>0,"Aynı gece susuzluk uyanıklık devresine ulaşıyor ve kuş su içebiliyor");

            var xml=XDocument.Load(store.FileName);
            xml.Root.Element("Mind").Element("Sleep").Remove();
            xml.Root.Element("Duration").Value="100";xml.Root.Element("Elapsed").Value="3";
            xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName);
            Check(!legacy.Mind.Sleep.Started&&legacy.Id==bird.Id,"Eski uyku kaydı geçmiş atım üretmeden açılıyor");
            Life.Advance(legacy,1);
            Check(legacy.Mind.Sleep.Started,"Eski kayıt bir sonraki yaşam adımında devreyi işletiyor");
        }
    }
}
