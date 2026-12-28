using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        static IEnumerable<Button> CareButtons(DependencyObject element){
            var b=element as Button;
            if(b!=null)yield return b;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(element);i++)
                foreach(var button in CareButtons(VisualTreeHelper.GetChild(element,i)))yield return button;
        }
        static void CarePanelChecks(string dir){
            RetinaChecks(Path.Combine(dir,"gorus"));
            PanelAccessChecks();
            var store=new Store(dir);
            var legacy=Fresh();legacy.Dirt=legacy.DropCount=17;legacy.WaterBowl=0;legacy.Bowl=new double[3];
            store.Save(legacy);
            var b=store.Load(new DateTime(legacy.SavedUtc,DateTimeKind.Utc).AddHours(3),true);
            Check(store.StartedManual&&b.Feeding.Manual&&!b.Feeding.FoodService&&!b.Feeding.WaterService&&
                b.Bowl.Sum()==0&&b.WaterBowl==0&&b.Dirt>=17&&b.Drunk==0&&b.Eaten==0&&b.OfflineMeals==0,
                "Eski kayda elle bakım çevrimdışı hesap öncesinde geçer, boş kaplar ve izler korunur");
            Life.Advance(b,120);
            Check(b.Bowl.Sum()==0&&b.WaterBowl==0&&b.OfflineMeals==0,"Açık oturum kendi kendine su veya yem koymaz");
            var time=DateTime.UtcNow;var signals=new CareSignals();signals.Begin(b.ObservationTime-2);
            signals.Sound(time,true,true);signals.Decode(b.ObservationTime-1,b.ObservationTime,new[]{"deneme","sesi"},false);
            Func<CareReading> read=()=>CareReading.Read(b,time,signals,true,true,time,1,true,false,time,1);
            var snapshot=read();
            Check(snapshot.Low&&snapshot.Warning.Contains("Suluk boş")&&snapshot.Warning.Contains("Yemlik boş")&&
                snapshot.Levels[0]==b.Health&&snapshot.Levels[1]==b.Hunger&&snapshot.Levels[2]==b.Thirst&&
                snapshot.Details.Contains("1 yaş")&&snapshot.Caption.Contains("deneme sesi")&&snapshot.Audio.Contains("algılanıyor"),
                "Panel beden ölçülerini, boş kapları ve o anda duyulan örneği gösterir");
            var before=Path.Combine(dir,"once.xml");var after=Path.Combine(dir,"sonra.xml");
            store.Export(before,b);
            for(int i=0;i<500;i++)read();
            store.Export(after,b);
            Check(File.ReadAllBytes(before).SequenceEqual(File.ReadAllBytes(after))&&!File.ReadAllText(after).Contains("deneme sesi"),
                "500 panel okuması kaydı değiştirmez, geçici konuşma metni diske çıkmaz");
            var calls=new List<CareTask>();
            var window=new CareWindow(read,x=>{calls.Add(x);return "";});var body=(FrameworkElement)window.Content;
            body.Measure(new Size(900,690));body.Arrange(new Rect(0,0,900,690));body.UpdateLayout();
            var buttons=CareButtons(body).ToArray();
            Check(buttons.Length==7&&buttons.All(btn=>!btn.IsDefault)&&!calls.Any()&&b.Bowl.Sum()==0&&b.WaterBowl==0,
                "Pencerede yalnızca yedi bakım düğmesi bulunur, açılması kaplara dokunmaz");
            foreach(var button in buttons)button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(calls.SequenceEqual(Enum.GetValues(typeof(CareTask)).Cast<CareTask>()),
                "Yedi düğme kendi kap ve temizlik işlemlerine birer kez bağlı");
            window.Close();
            var expected=Store.Read(after);Life.Advance(expected,120);Life.Advance(b,120);
            Check(expected.Seed==b.Seed&&expected.Action==b.Action&&expected.Mind.Intention==b.Mind.Intention&&
                expected.Trust==b.Trust&&expected.Stress==b.Stress,"Panelin okunması sonraki seçimleri veya rastgelelik dizisini değiştirmez");
            var act=b.Action;var intent=b.Mind.Intention;var stress=b.Stress;var trust=b.Trust;var social=b.Social;
            var seed=b.Seed;var hunger=b.Hunger;var thirst=b.Thirst;var drops=b.DropCount;
            DishCare.Apply(b,CareTask.Pellets);DishCare.Apply(b,CareTask.Water);DishCare.Apply(b,CareTask.Clean);
            DishCare.Apply(b,CareTask.Vegetables);DishCare.Apply(b,CareTask.Fruit);DishCare.Apply(b,CareTask.Walnut);
            Check(b.Bowl.SequenceEqual(new[]{5.0,4,1,.5})&&b.WaterBowl==40&&b.Dirt==0&&b.DropCount==drops&&b.Traces.Count==0&&
                b.Action==act&&b.Mind.Intention==intent&&b.Trust==trust&&b.Stress==stress&&b.Social==social&&b.Seed==seed&&
                b.Hunger==hunger&&b.Thirst==thirst&&b.Eaten==0&&b.Drunk==0&&b.CareHours.Sum()==0,
                "Elle servis ve temizlik yalnızca ortamı değiştirir, ödül vermez veya kuşu doyurmaz");
            DishCare.Apply(b,CareTask.Walnut);DishCare.Apply(b,CareTask.Fruit);
            for(int i=0;i<10;i++)DishCare.Apply(b,CareTask.Pellets);
            Check(b.Bowl.Sum()==40&&b.Nuts==.5&&b.Bowl[2]==1&&!DishCare.Available(b,CareTask.Pellets),
                "Pelet kapasiteyle sınırlı, taze gıdalar ve ceviz üst üste yığılmaz");
            store.Save(b);b=store.Load(new DateTime(b.SavedUtc,DateTimeKind.Utc),true);
            Check(!store.StartedManual&&b.Bowl.Length==4&&b.Nuts==.5&&b.Feeding.NutAt==b.Time&&b.Feeding.Manual,
                "Dört bileşen ve zamanları yeniden okunur, elle bakım sonraki açılışta da sürer");
            b.Crop[3]=.08;DishCare.Apply(b,CareTask.Mix);
            Check(b.Bowl.SequenceEqual(new[]{15.0,4,1,0})&&b.Crop[3]==.08,"Karışım kaptaki yemi yeniler, kursağı etkilemez");
            Life.Advance(b,30);
            Check(b.Crop[3]<.08&&b.Stomach[3]>0&&b.Intestine[3]>0&&b.Feeding.Valid(b.Time),
                "Ceviz sindirim zincirinden ayrı geçer");
            var sample=Fresh();sample.Time=60;sample.PersonSeen=sample.OwnerVisible=true;sample.Feeding.HandOver();
            var cup=new[]{new RoomItem{Class=41,X=.12}};
            sample.Attention.Language.See(sample,cup,time.AddSeconds(-1),time.AddSeconds(-1),null);
            sample.Time++;sample.Attention.Language.See(sample,cup,time,time,null);
            var live=CareReading.Read(sample,time,signals,true,true,time,1,true,false,time,1);
            var old=CareReading.Read(sample,time.AddSeconds(5),signals,true,true,time,1,true,false,time,1);
            Check(live.Camera.Contains("eşleşti")&&live.Objects.Contains("bardak")&&live.Screen.Contains("1 kuş")&&
                !old.Camera.Contains("eşleşti")&&!old.Objects.Contains("bardak")&&!old.Screen.Contains("1 kuş"),
                "Güncel ve doğrulanmış nesne, yüz ve kuş bilgileri eskidiğinde kaybolur");
            var closed=CareReading.Read(sample,time,signals,false,false,time,1,false,false,time,1);
            Check(!closed.Live&&!closed.Can.Any(x=>x)&&closed.Caption==""&&closed.Screen.Contains("kapalı"),
                "Akış yokken panel servis yapmaz, kapalı ekran izni tarama olarak görünmez");
            signals.Begin(61);signals.Decode(60,61,new[]{"eski"},false);signals.Decode(62,71,new[]{"gecikmiş"},false);
            Check(signals.Last(71)==""&&!signals.Active(time),"Önceki oturumdan ve gecikmiş çözümden ses taşınmaz");
            signals.Decode(72,73,new[]{"yeni"},false);signals.Decode(71,73,new[]{"önceki"},false);
            Check(signals.Last(74).Contains("yeni")&&signals.Last(80)=="","Sözcükler yakalama sırasını korur ve sekiz saniyede silinir");
            signals.Decode(82,83,new[]{"anlık"},false);signals.Clear();
            Check(signals.Last(83)==""&&Double.IsInfinity(signals.Opened),"Pencere kapanırken geçici metin temizlenir");
        }
    }
}
