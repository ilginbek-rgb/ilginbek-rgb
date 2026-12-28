using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void FoodSecurity()
        {
            double leastWater=100,leastEnergy=100,leastReserve=900;
            var grams=new double[3];
            for(int id=1;id<=4;id++){
                var b=Fresh();b.Id=new Guid(id,0,0,new byte[8]).ToString("N");b.Seed=id*371;
                b.Unassisted=true;b.Bowl=new double[3];b.WaterBowl=0;
                for(int second=0;second<7*86400;second++){
                    double eaten=b.Eaten;int food=(int)b.Meal;
                    Life.Advance(b,1);grams[food]+=b.Eaten-eaten;
                    leastWater=Math.Min(leastWater,b.Water);leastEnergy=Math.Min(leastEnergy,b.Energy);
                    leastReserve=Math.Min(leastReserve,b.Reserve);
                    if(b.WaterBowl<=0||b.Bowl[0]<=0||b.Bowl.Sum()>40.00001)throw new Exception("Kap erişimi");
                }
                Check(b.Vitals.Alive&&!b.Vitals.Unwell&&b.Time==7*86400&&b.Drunk>0&&b.Eaten>0&&b.Feeding.Valid(b.Time),"Yedi günlük bağımsız bakım, birey "+id);
            }
            double total=grams.Sum();
            Console.WriteLine("    Yedi gün, dört birey: tüketilen pelet / sebze / meyve %{0:F1} / %{1:F1} / %{2:F1}; en düşük su {3:F2} ml, enerji {4:F2} kJ, depo {5:F2} kJ",
                100*grams[0]/total,100*grams[1]/total,100*grams[2]/total,leastWater,leastEnergy,leastReserve);
            Check(leastWater>1&&leastEnergy>1&&leastReserve>1&&grams.All(g=>g>0),
                "Özerk beslenmede üç besin tüketiliyor, açlık ve susuzluk rezervleri tükenmiyor");
            var fresh=Fresh();fresh.Bowl=new[]{0.0,0,40};fresh.WaterBowl=0;
            Life.Advance(fresh,1);
            Check(fresh.Bowl.SequenceEqual(new[]{15.0,4,1})&&fresh.WaterBowl==40&&fresh.Eaten==0&&fresh.Drunk==0,
                "Tek ürüne dolmuş eski kap dengeli sunuma dönüyor, besinler önce kapta kalıyor");
            var offline=Fresh();Life.AdvanceAway(offline,2*86400);var online=Fresh();Life.Advance(online,2*86400);
            Check(online.Eaten==offline.Eaten&&online.Drunk==offline.Drunk&&online.Bowl.SequenceEqual(offline.Bowl)&&online.Seed==offline.Seed,
                "İki günlük boş ofiste çevrimiçi ve çevrimdışı beslenme ve seçimler eşleşiyor");
        }
        static void FeatherFeedback(string dir)
        {
            MeasuredFeathers(dir);
            WingTiming(dir);
            var b=Fresh();var f=b.Mind.Feathers;f.Wear[0]=1;
            f.GrowHour(.4,0);Check(f.Length[0]==0&&f.Replacements==1&&f.Length.Skip(1).All(x=>x==1),"Olgun telek tek kökten ayrılıyor");
            f.Wear[1]=1;for(int i=0;i<24;i++)f.GrowHour(.4,0);
            Check(f.Length[1]==1&&f.Length[0]>0&&f.Length[0]<.025,"Komşu telek yerinde kalırken boş kökten yeni telek yavaşça büyüyor");
            var rest=Fresh();b.Action=Act.Ucuyor;for(int i=0;i<100;i++){b.Time++;rest.Time++;f.Tick(b);rest.Mind.Feathers.Tick(rest);}
            Check(f.Afferent[0]>rest.Mind.Feathers.Afferent[0]+.1&&rest.Mind.Feathers.Replacements==0&&f.Replacements==1,
                "Hareket kanat duyusunu değiştiriyor, sıradan uçuş vuruşu telek dökmüyor");
            var control=Fresh();var trained=Fresh();double gain=0;
            foreach(var bird in new[]{control,trained}){
                var sense=bird.Mind.Feathers;
                for(int trial=0;trial<20;trial++){
                    sense.Displacement[1]=sense.Afferent[1]=.78;sense.Orient();sense.Begin();
                    bird.Action=bird==control?Act.Bakiniyor:Act.Taranıyor;
                    for(int i=0;i<22;i++){bird.Elapsed=i;bird.Time++;sense.Tick(bird);}
                    sense.Learn((int)(bird==control?Intent.Look:Intent.Preen));
                }
                Check(sense.ContactSide==1,"Tek taraflı duyu yerelleşiyor");
            }
            gain=trained.Mind.Feathers.Relief[(int)Intent.Preen];
            Check(gain>.24&&Math.Abs(control.Mind.Feathers.Relief[(int)Intent.Look])<.01,"Yalnız rahatlama doğuran deneyimin davranış değeri yükseliyor");
            int selected=0,naive=0,urgent=0,hydrated=0;
            for(int i=0;i<64;i++){
                for(int group=0;group<3;group++){
                    var bird=Fresh();bird.Seed=i*971+5;bird.Energy=135;bird.Water=group==2?1:27;
                    bird.Social=.05;bird.Fatigue=.10;bird.Stress=.10;
                    bird.Mind.Feathers.Afferent[1]=.65;
                    if(group!=0)bird.Mind.Feathers.Relief[(int)Intent.Preen]=gain;
                    var pick=bird.Mind.Decide(bird);
                    if(group==0&&pick==Intent.Preen)naive++;if(group==1&&pick==Intent.Preen)selected++;
                    if(group==1&&pick==Intent.Drink)hydrated++;
                    if(group==2&&pick==Intent.Drink)urgent++;
                }
            }
            Console.WriteLine("    Aynı duyu, 64 tohum: deneyimsiz / deneyimli tüy bakımı {0}/{1}; yoğun susuzlukta su {2}",naive,selected,urgent);
            Check(selected>naive&&urgent>hydrated+32,"Aynı beden sinyalinde deneyim gönüllü seçimi değiştiriyor ve acil susuzlukla yarışıyor");
            var left=new FeatherSense();var right=new FeatherSense();
            foreach(var pair in new[]{left,right}){
                pair.Afferent[0]=pair.Afferent[1]=.8;pair.Begin();
                pair.Afferent[pair==left?0:1]=.4;pair.Learn((int)Intent.Preen);
            }
            Check(Near(left.Relief[(int)Intent.Preen],.04)&&left.Relief.SequenceEqual(right.Relief),
                "İki kanat eşit yükteyken birindeki rahatlama iki tarafta da aynı ölçüde öğreniliyor");
            left.Afferent[0]=.8;left.Afferent[1]=.4;left.Begin();
            left.Afferent[0]=.4;left.Afferent[1]=.8;left.Learn((int)Intent.Look);
            Check(Math.Abs(left.Relief[(int)Intent.Look])<1e-12,"Sadece taraf değiştiren yük rahatlama olarak öğrenilmiyor");
            b.Mind.Feathers.Afferent[0]=.6;b.Mind.Feathers.Afferent[1]=.5;b.Mind.Feathers.Begin();
            var store=new Store(dir);store.Save(b);var saved=Store.Read(store.FileName);
            Check(Near(saved.Mind.Feathers.TotalBefore,1.1),"İki kanadın seçim anındaki yükü kayıt dönüşünde korunuyor");
            Check(saved.Mind.Feathers.Length.SequenceEqual(f.Length)&&saved.Mind.Feathers.Wear.SequenceEqual(f.Wear)&&saved.Mind.Feathers.Replacements==1,"Tüy yaşı ve büyümesi kayıt dönüşünde korunuyor");
            var legacy=XDocument.Load(store.FileName);var feathers=legacy.Root.Element("Mind").Element("Feathers");
            feathers.Element("TotalBefore").Remove();var mid=Path.Combine(dir,"onceki-eylem.xml");legacy.Save(mid);
            var prior=Store.Read(mid).Mind.Feathers;prior.Afferent[0]=prior.Afferent[1]=.4;prior.Learn((int)Intent.Play);
            Check(prior.TotalBefore==-1&&Near(prior.Relief[(int)Intent.Play],.04),"Eski kayıtta sürmekte olan deneyim eski ölçüsüyle bir kez tamamlanabiliyor");
            feathers.Remove();legacy.Root.Element("Feeding").Remove();
            var path=Path.Combine(dir,"onceki.xml");legacy.Save(path);saved=Store.Read(path);
            Check(saved.Id==b.Id&&saved.Mind.Feathers.Length.All(x=>x==1)&&saved.Feeding.Valid(saved.Time),"Önceki kayıtta kimlik korunuyor ve yeni beden duyusu sağlam başlıyor");
        }
        static double ResidualExperience(int side,bool moreContact){
            var bird=Fresh();var f=bird.Mind.Feathers;var choice=moreContact?Intent.Preen:Intent.Eat;
            for(int bout=0;bout<28;bout++){
                f.Displacement[side]=f.Afferent[side]=.85;f.Orient();
                bird.Action=Act.Taranıyor;
                for(int t=0;t<8;t++){bird.Elapsed=t;bird.Time++;f.Tick(bird);}
                f.Begin();bird.Action=moreContact?Act.Taranıyor:Act.Yiyor;
                for(int t=0;t<16;t++){bird.Elapsed=t;bird.Time++;f.Tick(bird);}
                f.Learn((int)choice);
            }
            return f.Relief[(int)choice];
        }
        static void WingTiming(string dir){
            double accidental=ResidualExperience(0,false),active=ResidualExperience(0,true);
            Console.WriteLine("    Önceki temastan sonra 28 deney · yemek {0:F5}, yeni tüy teması {1:F5}",accidental,active);
            Check(Math.Abs(accidental)<.001&&active>.16&&Near(accidental,ResidualExperience(1,false))&&Near(active,ResidualExperience(1,true)),
                "Önceki gagalama temasının süren duyusu sonraki öğüne yazılmıyor, yeni temas iki kanatta da öğreniliyor");
            var intake=new double[2];var outcome=new double[2];
            for(int group=0;group<2;group++){
                var b=Fresh();var f=b.Mind.Feathers;b.Energy=30;b.Water=27;b.Fatigue=.08;b.DayOffset=40000;
                b.Station=b.Target=Place.Yemlik;b.Action=Act.Taranıyor;f.Displacement[0]=f.Afferent[0]=.85;f.Orient();
                for(int t=0;t<8;t++){b.Elapsed=t;b.Time++;f.Tick(b);}
                if(b.Mind.Decide(b)!=Intent.Eat)throw new InvalidOperationException("Beslenme denemesinin başlangıç seçimi");
                b.Action=group==1?Act.Yiyor:Act.Izliyor;b.Elapsed=0;b.Duration=16;Life.Advance(b,12);b.Mind.Learn(b);
                intake[group]=b.Eaten;outcome[group]=b.Mind.Effects[(int)Intent.Eat*8];
                Check(Math.Abs(f.Relief[(int)Intent.Eat])<.001&&b.WaterBowl>0&&b.Bowl.Sum()>0,
                    "Dolu kaplarla öğün denemesinde önceki kanat rahatlaması besine bağlanmıyor · "+group);
            }
            Check(intake[0]==0&&intake[1]>0&&outcome[1]>outcome[0],"Aynı beslenme niyetinde gerçekten yutulan lokmalar daha güçlü tokluk beklentisi oluşturuyor");
            foreach(int wing in new[]{0,1})foreach(bool earlier in new[]{false,true}){
                var b=Fresh();var f=b.Mind.Feathers;b.Action=Act.Izliyor;
                f.Afferent[wing]=f.Displacement[wing]=.52;f.Wear[wing*FeatherSense.Primaries]=1;
                if(earlier)f.GrowHour(.4,0);
                f.Tick(b);f.Begin();
                if(!earlier)f.GrowHour(.4,0);
                for(int t=0;t<15;t++){b.Time++;f.Tick(b);}
                f.Learn((int)Intent.Meet);
                Check(f.Afferent[wing]>.58&&f.Replacements==1&&Math.Abs(f.Relief[(int)Intent.Meet])<.001,
                    "Telek kökü duyulurken zaman komşuluğu izlemeye ceza vermiyor · kanat "+wing+" · kök önce "+earlier);
            }
            var open=Fresh();var sense=open.Mind.Feathers;
            open.Action=Act.Taranıyor;sense.Afferent[0]=sense.Displacement[0]=.85;sense.Orient();
            for(int t=0;t<8;t++){open.Elapsed=t;open.Time++;sense.Tick(open);}
            sense.Begin();open.Action=Act.Yiyor;open.Duration=16;open.Elapsed=0;
            for(int t=0;t<4;t++){open.Time++;open.Elapsed++;sense.Tick(open);}
            var store=new Store(Path.Combine(dir,"duyu-zamani"));store.Save(open);var resumed=Store.Read(store.FileName);
            for(int t=0;t<12;t++)foreach(var b in new[]{open,resumed}){b.Time++;b.Mind.Feathers.Tick(b);}
            foreach(var b in new[]{open,resumed})b.Mind.Feathers.Learn((int)Intent.Eat);
            Check(sense.Afferent.SequenceEqual(resumed.Mind.Feathers.Afferent)&&sense.Relief.SequenceEqual(resumed.Mind.Feathers.Relief),
                "Öğünün ortasında kayıt edilince önceki duyunun zamanlaması aynı şekilde tamamlanıyor");
            var finished=(double[])sense.Relief.Clone();sense.Learn((int)Intent.Eat);
            Check(finished.SequenceEqual(sense.Relief),"Aynı son duyu ikinci kez okununca bitmiş deneyim bağlantıyı tekrar değiştirmiyor");
            var old=XDocument.Load(store.FileName);var fields=old.Root.Element("Mind").Element("Feathers");
            foreach(string name in new[]{"HeldInput","ExpectedAfferent","Forecasting","SensoryStep"})fields.Element(name).Remove();
            var previous=Path.Combine(dir,"duyu-oncesi.xml");old.Save(previous);var legacy=Store.Read(previous);
            var lf=legacy.Mind.Feathers;double initial=lf.Relief[(int)Intent.Look],amount=lf.Before*(lf.TotalBefore-lf.Afferent.Sum())/lf.TotalBefore;
            double expected=initial+.2*Math.Min(1,4*lf.Before)*(amount-initial);
            lf.Learn((int)Intent.Look);
            Check(legacy.Id==open.Id&&Near(lf.Relief[(int)Intent.Look],expected),
                "Önceki sürümün yarım deneyimi kendi iki kanat ölçümüyle açılıyor");
            var counts=new int[4,10];
            for(int context=0;context<4;context++)for(int i=0;i<96;i++){
                var b=Fresh();b.Seed=i*971+5;b.Energy=context==1?28:134;b.Water=27;b.Fatigue=b.Stress=.10;
                b.Social=context==2?.85:.05;b.ExploreNeed=.09;b.DayOffset=40000;
                b.PersonSeen=true;b.PersonTrust=.65;b.VisiblePerson=new Person{Trust=.65};
                var f=b.Mind.Feathers;f.Afferent[i%2]=context==2?.10:.70;
                f.Relief[(int)Intent.Preen]=context==3?0:active;f.Relief[(int)Intent.Eat]=accidental;
                counts[context,(int)b.Mind.Decide(b)]++;
            }
            Console.WriteLine("    96 eşlenmiş tohum · belirgin kanat duyusunda bakım {0} (deneyimsiz {1}), açlıkta yeme {2}, sosyal bağlamda insanla ilgilenme {3}",
                counts[0,(int)Intent.Preen],counts[3,(int)Intent.Preen],counts[1,(int)Intent.Eat],counts[2,(int)Intent.Meet]);
            Check(counts[0,(int)Intent.Preen]>counts[3,(int)Intent.Preen]+30&&
                counts[1,(int)Intent.Eat]>counts[0,(int)Intent.Eat]+30&&counts[2,(int)Intent.Meet]>counts[0,(int)Intent.Meet]+30,
                "Aynı öğrenilmiş bağlantılarla bakım, insan ilgisi ve beslenme beden koşullarına göre seçilebiliyor");
        }
        static void FallingFeatherClock(){
            int paths=0;
            foreach(int wing in new[]{0,1})foreach(bool queuedAtRelease in new[]{false,true}){
                var birds=new[]{Fresh(),Fresh()};var plumage=new[]{new Plumage(),new Plumage()};
                var falling=new Model3D[2];
                for(int frame=0;frame<7;frame++){
                    double age=new[]{-.25,0,.25,1,1.125,5,5.125}[frame];
                    for(int i=0;i<2;i++){
                        var b=birds[i];At(b,100+age);
                        if(i==1&&(frame==1&&queuedAtRelease||frame==3&&!queuedAtRelease))b.Fraction=7.25;
                        b.Mind.Feathers.Length[wing*FeatherSense.Primaries+6]=frame==0?1:0;
                        var m=new BirdMotion();m.Sample(b,b.ObservationTime,false);
                        var root=plumage[i].Root;int prior=root.Children.Count;
                        plumage[i].Pose(b,m,new Vector3D(0,0,1));
                        if(frame==1){
                            if(root.Children.Count!=prior+1)throw new Exception("Dökülen telek görünmedi");
                            falling[i]=root.Children[root.Children.Count-1];
                        }
                        if(frame>0&&root.Children.Contains(falling[i])!=(age<=5))
                            throw new Exception("Dökülen telek işlenmemiş sürede kayboldu · "+wing+"/"+age);
                    }
                    if(frame>0&&age<=5&&falling[0].Transform.Value!=falling[1].Transform.Value)
                        throw new Exception("Dökülen teleğin yeri çizim kuyruğuyla değişti");
                }
                paths++;
            }
            Check(paths==4,"Dört dökülmede teleğin düşüşü ve görünme süresi, bırakıldığı anda ya da düşerken biriken süreden etkilenmiyor");
        }
        static void WingFollicleMesh()
        {
            FallingFeatherClock();
            var b=Fresh();var wing=new FeatherWing(-1);var m=new BirdMotion();var f=b.Mind.Feathers;
            b.Action=Act.Taranıyor;var gaze=new GazeMotion();b.PersonSeen=true;b.FaceArea=.17;
            foreach(int side in new[]{0,1}){
                f.ContactSide=side;int touches=0,clear=0;
                for(int frame=0;frame<400;frame++){
                    double age=frame/25.0;b.Elapsed=(int)age;b.Time=100+b.Elapsed;b.Fraction=age-b.Elapsed;
                    m.Sample(b,100+age,false);gaze.Update(b,m,100+age);
                    var beak=FeedingPose.LocalTip(m);
                    double gap=Math.Abs(beak.X)-GreyMesh.Data.Profile.At(side==0?-1:1,beak.Y,beak.Z);
                    double contact=FeatherContact.At(beak,m.Spread).Pressure;
                    if(contact>.85&&Math.Abs(gap)<.028&&Math.Sign(beak.X)==(side==0?-1:1))touches++;
                    if(contact==0&&gap>.045)clear++;
                }
                Check(touches>=4&&clear>=4,"Görünen yüze rağmen gaga seçilen kanadın yüzeyine ulaşıyor ve geri çekiliyor");
            }
            foreach(double open in new[]{0.0,.38,1}){
                m.Spread=open;f.Length[6]=1;wing.Update(m,f);var mesh=(MeshGeometry3D)wing.Model.Geometry;
                var before=mesh.Positions;f.Length[6]=0;wing.Update(m,f);
                int moved=0;for(int i=0;i<before.Count;i++)if((before[i]-mesh.Positions[i]).Length>.0000001)moved++;
                Check(moved>=40&&moved<=45&&wing.Released!=null&&((MeshGeometry3D)wing.Released.Geometry).Positions.Count==45,
                    "Tek teleğin kaybı ve serbest geometrisi, kanat açıklığı "+open);
                wing.Update(m,f);Check(wing.Released==null,"Aynı dökülme sonraki karede tekrarlanmıyor");
            }
        }
    }
}
