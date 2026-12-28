using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void RunWakingStudy(string folder){
            WakingChecks(Path.Combine(folder,"uyanik"));
            FoodSecurity();Metabolism();Autonomy();Planning();MonthAtHome();
            FallingSignals(Path.Combine(folder,"beden"));SignalTiming(Path.Combine(folder,"zaman"));
            WatchFromPerch();RepeatedRouteDecisions();
            LearnedSocialDecisions(Path.Combine(folder,"sosyal"));VoluntaryFlightAndFeeding();
            Console.WriteLine("{0} kontrol geçti. {1}",passed,folder);
        }
        static Bird WakingSubject(int seed){
            var bird=Fresh();bird.Seed=seed;bird.DayOffset=12*3600;bird.Duration=1;
            bird.Energy=140;bird.Water=28;bird.Fatigue=bird.Stress=bird.Social=bird.ExploreNeed=.08;
            return bird;
        }
        static void WakingChecks(string folder){
            var fresh=Fresh();
            Check(fresh.Taste.Distinct().Count()==1&&Enumerable.Range(0,3).All(i=>fresh.Feeding.SwallowedTrace(i,0)==0),
                "İlk lokmadan önce hiçbir besine özel tat üstünlüğü veya yenmiş pay atanmıyor");
            fresh.Feeding.Swallowed(1,2);
            Check(Near(fresh.Feeding.SwallowedTrace(1,2),1-Math.Exp(-2.0/8))&&Near(fresh.Feeding.SwallowedTrace(0,2),0),
                "Yutulan iki gram sebzenin izi yalnız o besinin duyu yoluna ulaşıyor");
            var looking=WakingSubject(91);var playing=WakingSubject(91);
            foreach(var bird in new[]{looking,playing}){
                bird.Station=bird.Target=Place.Oyuncak;bird.Duration=600;
                bird.Action=bird==playing?Act.Oynuyor:Act.Bakiniyor;
            }
            Life.Advance(looking,20);Life.Advance(playing,20);
            Check(looking.ExploreNeed==playing.ExploreNeed&&playing.Action==Act.Oynuyor&&looking.Action==Act.Bakiniyor,
                "Aynı duruş yerinde oyun etiketi araştırma ihtiyacını kendiliğinden azaltmıyor");
            playing.Station=Place.Yemlik;Life.Advance(playing,1);Life.Advance(looking,1);
            Check(playing.ExploreNeed<looking.ExploreNeed,"Değişen dayanak konumu araştırma devresinde duyusal geri bildirim üretiyor");
            var close=new MotorPool(1);var spaced=new MotorPool(1);
            close.Open(0);spaced.Open(0);
            close.Receive(0,.001,true);close.Receive(0,.002,true);
            spaced.Receive(0,.001,true);spaced.Receive(0,.101,true);
            Check(close.Receive(0,.003,true)&&!spaced.Receive(0,.201,true),
                "Aynı üç uyarıcı atım yalnız zaman içinde yeterince yakınsa motor zarını ateşliyor");
            Check(spaced.Recruit(Fresh())<0,"Etkin motor yolu bulunmayınca eylem atımı üretilmiyor");
            var seeds=new Random(2612);const int n=192;
            foreach(var motor in new[]{Intent.Eat,Intent.Drink,Intent.Play}){
                int receptor=motor==Intent.Eat?0:motor==Intent.Drink?1:6;
                var hits=new int[3];
                for(int trial=0;trial<n;trial++){
                    int seed=seeds.Next();
                    for(int group=0;group<3;group++){
                        var bird=WakingSubject(seed);
                        if(group!=0){
                            if(motor==Intent.Eat)bird.Energy=20;
                            if(motor==Intent.Drink)bird.Water=2;
                            if(motor==Intent.Play)bird.ExploreNeed=.95;
                        }
                        if(group==2)bird.Mind.Waking.Afferents[(int)motor*8+receptor]=0;
                        Life.Advance(bird,1);
                        if(bird.Mind.Waking.Motors.Fired==(int)motor&&bird.Mind.Intention==motor)hits[group]++;
                    }
                }
                Console.WriteLine("{0}, {1} eşlenmiş başlangıç. Düşük girdi {2}, güçlü girdi {3}, tek sinaps kesik {4}",
                    motor,n,hits[0],hits[1],hits[2]);
                Check(hits[1]>hits[0]+30&&hits[1]>hits[2]+30,"Beden girdisi ve tek sinaps normal yaşam adımındaki seçimi değiştiriyor · "+motor);
            }
            var b=WakingSubject(418);
            Life.Advance(b,900);var store=new Store(folder);store.Save(b);var restored=Store.Read(store.FileName);
            Check(b.Mind.Waking.Motors.Voltage.SequenceEqual(restored.Mind.Waking.Motors.Voltage)&&
                b.Mind.Waking.Motors.Adaptation.SequenceEqual(restored.Mind.Waking.Motors.Adaptation)&&
                b.Mind.Waking.OrientingTrace==restored.Mind.Waking.OrientingTrace&&b.Mind.Waking.FamiliarGrip==restored.Mind.Waking.FamiliarGrip&&
                b.Mind.Waking.Afferents.SequenceEqual(restored.Mind.Waking.Afferents),
                "Kayıt dönüşünde bütün motor zarları, bağlantılar ve uyarlanma izleri birebir korunuyor");
            for(int t=0;t<900;t++){
                Life.Advance(b,1);Life.Advance(restored,1);
                if(b.Action!=restored.Action||b.Mind.Intention!=restored.Mind.Intention||b.Seed!=restored.Seed)
                    throw new Exception("Uyanık motor devresinin kayıt dönüşü ayrıştı");
            }
            Check(b.Eaten==restored.Eaten&&b.Drunk==restored.Drunk&&b.Energy==restored.Energy&&
                b.Mind.Waking.Motors.Adaptation.SequenceEqual(restored.Mind.Waking.Motors.Adaptation),
                "Yeniden açılan bireyde 900 adımın seçimleri, tüketim ve motor uyarlanması aynı");
            var old=XDocument.Load(store.FileName);
            old.Root.Element("Mind").Element("Waking").Remove();
            var path=Path.Combine(folder,"legacy.xml");old.Save(path);
            var legacy=Store.Read(path);
            Check(legacy.Id==b.Id&&legacy.Mind.Waking.Valid()&&legacy.Mind.Experience.Sum()>0&&
                legacy.Mind.Waking.Motors.LastTime==-1,"Eski kayıtta motor devresi geçmiş atım uydurmadan açılıyor");
        }
    }
}
