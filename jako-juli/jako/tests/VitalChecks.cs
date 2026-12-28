using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Web.Script.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird WithoutDrink()
        {
            var b=Fresh();b.Bowl=new[]{40.0,0,0};b.WaterBowl=0;
            b.Feeding.FoodService=b.Feeding.WaterService=false;
            return b;
        }
        static void VitalChecks(string dir)
        {
            SleepCircuitChecks(Path.Combine(dir,"uyku"));
            WakingChecks(Path.Combine(dir,"uyanik"));
            MaleReproductionChecks(Path.Combine(dir,"ureme"));
            var low=WithoutDrink();Life.AdvanceAway(low,14*86400);
            Check(low.Vitals.Cause==Failure.Dehydration&&low.Vitals.Unwell&&low.Eaten>0&&low.Drunk==0,
                "Su girişi kesilen birey yem yese bile zamanla hastalanıp sıvı kaybından ölebiliyor");
            var hungry=Fresh();hungry.Bowl=new double[3];hungry.Feeding.FoodService=false;
            Life.Advance(hungry,20*86400);
            Check(hungry.Vitals.Cause==Failure.Starvation&&hungry.Drunk>0&&hungry.Eaten==0&&hungry.Reserve<35&&hungry.Health==0,
                "Su içebilen birey uzun besin yokluğunda depolarını tüketiyor ve yaşamını yitiriyor");
            var recovering=WithoutDrink();
            while(recovering.Vitals.FluidDamage<.12&&recovering.Time<3*86400)Life.Advance(recovering,60);
            double damage=recovering.Vitals.FluidDamage,ill=recovering.Vitals.Illness;
            recovering.Feeding.FoodService=recovering.Feeding.WaterService=true;
            Life.AdvanceAway(recovering,3*86400);
            Check(damage>=.12&&recovering.Vitals.Alive&&recovering.Drunk>0&&recovering.Vitals.FluidDamage<.02&&recovering.Vitals.Illness<ill,
                "Su erişimi zamanında geri geldiğinde içme, emilim ve günlere yayılan toparlanma gerçekleşiyor");
            var stress=Fresh();var calm=Fresh();
            for(int i=0;i<300;i++){
                stress.Attention.Hear(stress,new Motif());Life.Advance(stress,1);Life.Advance(calm,1);
            }
            Check(stress.Stress>calm.Stress+.03,"Tekrarlanan dikkat çekici ses deneyimi akut stresi yükseltiyor");
            double peak=stress.Stress;Life.Advance(stress,14400);Check(stress.Stress<peak,"Sakin dönemde akut stres geriliyor");
            var stressed=Fresh();stressed.Stress=.95;
            for(int i=0;i<2*86400;i++)stressed.Vitals.Tick(stressed,false);
            Check(stressed.Vitals.Alive&&stressed.Vitals.Unwell&&stressed.Vitals.Strain>.8,"Yeterli enerji ve su varken süregelen yüksek stres hastalık yükü oluşturuyor");
            var store=new Store(dir);store.Save(low);double end=low.Time;int decisions=low.Mind.Experience.Sum();
            Life.FillWater(low);Life.ObserveBird(low,true);Life.Advance(low,300000);Life.AdvanceAway(low,300000);
            var same=store.Load(DateTime.UtcNow.AddDays(60));
            Check(low.Time==end&&low.WaterBowl==0&&!low.ScreenBird&&same.Id==low.Id&&same.Time==end&&same.Vitals.DiedAt==end&&
                same.Mind.Experience.Sum()==decisions&&!same.Vitals.Alive,"Yeniden açma, bakım ve uzun yokluk ölümden sonra aynı bireyi ve hafızayı koruyor");
            var old=Fresh();store.Save(old);var xml=XDocument.Load(store.FileName);xml.Root.Element("Sex").Remove();xml.Root.Element("Vitals").Remove();xml.Save(store.FileName);
            var legacy=store.Load(new DateTime(old.SavedUtc,DateTimeKind.Utc));store.Save(legacy);legacy=Store.Read(store.FileName);
            Check(legacy.Id==old.Id&&legacy.Sex==BirdSex.Male&&legacy.Vitals.Alive&&legacy.Vitals.Illness==0,"Önceki Jako kaydı aynı kimlikle sağlıklı başlangıca ve erkek kaydına geçiyor");
            var peer=new PlumageMemory{Encounters=5,VisitStart=400};
            peer.ApproachOutcome(.8,2);double first=peer.Attachment;peer.ApproachOutcome(.8,2);
            var adult=Fresh();adult.Time=5*365.25*86400;adult.Water=26;adult.Energy=130;
            Check(first>0&&first==peer.Attachment&&peer.PairInterest(Fresh(),1)==0&&peer.PairInterest(adult,1)>0&&peer.PairInterest(adult,0)==0,
                "Yetişkin bireyde tanınan kuşa seçici yakınlık oluşabiliyor, tek görüşmede tekrar tekrar pekişmiyor");
            for(int i=0;i<12;i++){peer.VisitStart+=600;peer.ApproachOutcome(-.8,2);}
            Check(peer.PairInterest(adult,1)==0,"Uzaklaşma deneyimi yetişkin bireyin önceki yakınlığını çözebiliyor");
            var shared=new HabitatPresence(dir);var utc=DateTime.UtcNow;
            var body=new System.Drawing.Rectangle(-980,50,100,150);
            var left=new System.Windows.Point(-1200,245.5);var right=new System.Windows.Point(12,247.5);
            shared.Publish(legacy,body,left,right,1.5,"perched",utc,new System.Drawing.Rectangle(-1150,210,56,22),new System.Drawing.Rectangle(-90,212,56,22));
            var json=new JavaScriptSerializer();string presence=Path.Combine(dir,"jako.json");
            var panel=json.Deserialize<System.Collections.Generic.Dictionary<string,object>>(File.ReadAllText(presence));
            var perch=(System.Collections.Generic.Dictionary<string,object>)panel["perch"];
            var bowls=(System.Collections.ArrayList)panel["bowls"];
            var food=(System.Collections.Generic.Dictionary<string,object>)bowls[0];var water=(System.Collections.Generic.Dictionary<string,object>)bowls[1];
            Check((string)food["kind"]=="food"&&Convert.ToDouble(food["radius"])==28&&Convert.ToDouble(food["x"])== -1122&&(string)water["unit"]=="mL",
                "İki kap, ortak sözleşmenin fiziksel ağız merkezi ve yarıçapı ile okunuyor");
            Check((string)panel["id"]==legacy.Id&&(string)panel["sex"]=="Male"&&Convert.ToDouble(panel["scaleFactor"])==1.5
                &&Convert.ToDouble(perch["x0"])==-1200&&Convert.ToDouble(perch["y1"])==247.5&&(string)panel["pose"]=="perched",
                "Duruş, ölçek ve dal uçları işaretli fiziksel piksel koordinatlarıyla yayımlanıyor");
            legacy.Mind.Intention=Intent.Meet;
            shared.Publish(legacy,body,left,right,1.5,"perched",utc.AddSeconds(5));
            panel=json.Deserialize<System.Collections.Generic.Dictionary<string,object>>(File.ReadAllText(presence));
            Check(!panel.ContainsKey("target")&&!panel.ContainsKey("pairInterest")&&!panel.ContainsKey("intention")&&(string)panel["pose"]=="perched",
                "İçsel amaç değiştiğinde aynı fiziksel duruş aynı gözlemi yayımlıyor");
            shared.Withdraw();Check(!File.Exists(presence),"Oturum kapanınca paylaşılan görünürlük geri çekiliyor");
        }
    }
}
