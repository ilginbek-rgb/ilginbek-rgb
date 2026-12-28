using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Media.FaceAnalysis;

namespace Tunek
{
    public static partial class Checks
    {
        static int passed;
        static void Check(bool ok,string name)
        {if(!ok)throw new Exception(name);Console.WriteLine("OK  "+name);passed++;}
        static bool Near(double a,double b){return Math.Abs(a-b)<.000001;}
        static Bird Fresh(){return new Bird {Seed=77,Id="eb4c558cbe214ebe98871752479e3bc3"};}
        static void Metabolism()
        {
            var s=Fresh();var acts=new HashSet<Act>();bool restedAfterDrop=false;
            var start=Fresh();Life.Advance(start,6);
            Check(start.Mind.Acting&&start.Mind.Waking.Motors.Fired==(int)start.Mind.Intention,
                "İlk bakınmanın ardından eylemi uyanık motor devresindeki atım başlatıyor");
            double bites=0,sips=0;
            for(int i=0;i<32400;i++){
                double energy=s.Energy,hydration=s.Water,ate=s.Eaten,drank=s.Drunk;
                double f=s.Bowl.Sum(),water=s.WaterBowl;
                bool stock=s.Feeding.FreshAt<0||s.Time+1-s.Feeding.FreshAt>=7200||s.Bowl[0]<2;
                bool refill=s.Feeding.WaterAt<0||s.Time+1-s.Feeding.WaterAt>=86400||water<5;
                var previous=s.Action;var location=s.Station;Life.Advance(s,1);
                if(!stock){if(!Near(f-s.Bowl.Sum(),s.Eaten-ate))throw new Exception("Yemlik dengesi");bites+=s.Eaten-ate;}
                if(!refill){if(!Near(water-s.WaterBowl,s.Drunk-drank))throw new Exception("Suluk dengesi");sips+=s.Drunk-drank;}
                if(s.Eaten>ate && (previous!=Act.Yiyor||location!=Place.Yemlik))throw new Exception("Yemlik teması");
                if(s.Drunk>drank && (previous!=Act.Iciyor||location!=Place.Suluk))throw new Exception("Suluk teması");
                if(Math.Abs(s.Energy-energy)>.15||Math.Abs(s.Water-hydration)>.05)throw new Exception("Ani fizyoloji sıçraması");
                if(s.DropCount>0&&s.Action==Act.Dinleniyor)restedAfterDrop=true;
                acts.Add(s.Action);
            }
            Check(bites>0,"Yemlikte yenilen gramlar kaptan birebir düşüyor");
            Check(sips>0,"İçilen mililitreler suluktan birebir düşüyor");
            Check(acts.Contains(Act.Yuruyor)&&acts.Contains(Act.Yiyor)&&s.DropCount>0&&restedAfterDrop,"Yemliğe hareket, yeme, sindirim, boşaltım ve ardından dinlenme");
            Check(s.Traces.All(t=>t.Feces>0&&t.Urate>0&&t.Liquid>0),"Dışkı, ürat ve sıvı bileşenleri aynı izde");
            Check(true,"32.400 adımda enerji ve hidrasyon sürekliliği, tek etkin eylem ve istasyon önkoşulları");
            var empty=Fresh();empty.Action=Act.Bakiniyor;empty.Duration=10001;Life.Advance(empty,10000);
            Check(empty.DropCount==0&&empty.Feces==0&&empty.Urate==0,"Tüketimsiz sahnede rastgele dışkı üretilmiyor");
            var pulse=Fresh();pulse.Action=Act.Bakiniyor;pulse.Duration=6000;pulse.Crop[0]=1;
            Life.Advance(pulse,1);Check(pulse.Stomach[0]>0&&pulse.Intestine[0]==0&&pulse.Feces==0,"Kursaktan mideye geçiş anında emilim yapmıyor");
            Life.Advance(pulse,5000);double passedMass=pulse.Traces.Sum(t=>t.Feces)+pulse.Feces;
            double absorbed=1-pulse.Crop[0]-pulse.Stomach[0]-pulse.Intestine[0];
            Check(Near(passedMass,absorbed*.90*.21),"Ölçülü pelet öğününün sindirilemeyen kuru fraksiyonu korunuyor");
            var food=Fresh();double gut=food.Crop.Sum(),before=food.Energy;
            Life.Fill(food,Food.Meyve);Life.FillWater(food);Check(food.Crop.Sum()==gut&&food.Energy==before&&food.Water==20,"Kap doldurmak bedeni doğrudan değiştirmiyor");
            Life.Clean(s);Check(s.Dirt==0&&s.Traces.Count==0&&s.DropCount>0,"Temizlik sahneyi temizliyor ve boşaltım geçmişini koruyor");
        }
        static void ClockAndMemory()
        {
            var a=Fresh();var b=Fresh();
            Life.Advance(a,3600);for(int i=0;i<7200;i++)Life.Advance(b,.5);
            Check(a.Time==3600 && a.Energy==b.Energy&&a.Fatigue==b.Fatigue&&a.Seed==b.Seed&&Near(a.AgeDays,365.25+1.0/24),"Zaman ölçeği ve kesirli adımlar aynı sonucu veriyor");
            a.Paused=true;double t=a.Time;Life.Advance(a,86400);Check(a.Time==t,"Duraklatma ortak saati donduruyor");
            var now=DateTime.UtcNow;a.Paused=false;a.SavedUtc=now.AddDays(-14).Ticks;
            int choices=a.Mind.Experience.Sum(),drops=a.DropCount;Life.Offline(a,now);
            Check(a.Time==t+14*86400&&a.Mind.Experience.Sum()>choices+100&&a.DropCount>drops&&a.OfflineMeals>0,"14 gün kapalıyken yaş, sindirim, bakım ve öğrenilen kararlar birlikte ilerliyor");
            var alone=Fresh();alone.Unassisted=true;alone.Bowl=new double[3];alone.WaterBowl=0;Life.AdvanceAway(alone,3600);
            Check(alone.OfflineMeals>0&&alone.Bowl[0]>0&&alone.WaterBowl>0&&alone.Eaten>0,"Eski yalnız bakım seçeneğinde bile boş kaplar ilk saniyede dolar ve Jako kendi seçtiği öğünü yer");
            Life.AdvanceAway(alone,7200);Check(alone.OfflineMeals>0&&alone.Time==10800,"Uzun yoklukta bakım devreye giriyor ve geçen süre korunuyor");
            var s=Fresh();s.Station=Place.Yemlik;
            var pattern=Acoustics.Encode(Tone(180));var other=Acoustics.Encode(Tone(410));
            var m=Acoustics.Hear(s,pattern,"A");
            Check(m!=null&&!m.Ready(s.Time)&&Acoustics.Rehearse(s)==null,"Tek bir ses örneği hemen taklide dönüşmüyor");
            s.Time=55;Acoustics.Hear(s,pattern,"A");s.Time=100;Acoustics.Hear(s,pattern,"B");
            Check(s.Sounds.Count==1&&m.Sessions==2&&m.Heard==3&&m.Locations[(int)Place.Yemlik]==3,"Tekrarlanan akustik örüntü oturumlar ve çevre bağlamı ile öğreniliyor");
            Check(Acoustics.Distance(pattern,pattern)<Acoustics.Distance(pattern,other),"Akustik benzerlik eş örnekle farklı perdeyi ayırıyor");
            Acoustics.Rehearse(s);double skill=m.Skill;int shortLength=Acoustics.Render(m).Length;
            Check(Acoustics.Reward(s)&&!Acoustics.Reward(s),"Tek bir ses denemesine verilen karşılık bir kez öğreniliyor");
            for(int i=0;i<8;i++){s.Time+=180;Acoustics.Hear(s,pattern,"B");Acoustics.Rehearse(s);}
            Check(m.Skill>skill&&m.Trials.Count>1&&Acoustics.Render(m).Length>shortLength,"Deneyimle üretilen dalga biçiminin süresi ve söyleyiş gelişiyor");
            int prior=m.Attempts;Life.Advance(s,7200);
            Check(m.Attempts>prior,"Dinlenme ve bakım sürerken herhangi bir kullanıcı komutu olmadan yeni taklit deniyor");
            var sleeping=Fresh();sleeping.Action=Act.Uyuyor;Check(Acoustics.Hear(sleeping,pattern,"C")==null,"Uyuyan kuş ses örneğini öğrenmiyor");
            var social=Fresh();double initial=social.Trust;
            for(int i=0;i<100;i++)Life.Care(social,"Oyun");
            Check(social.Trust-initial<.005,"Tek oturumda tekrarlı tıklama güveni doldurmuyor");
        }
        static short[] Tone(double hz)
        {
            var a=new short[16000];
            for(int i=0;i<a.Length;i++){double t=i/16000.0;a[i]=(short)(6000*Math.Sin(2*Math.PI*hz*t)*(0.6+.4*Math.Sin(2*Math.PI*3*t)));}
            return a;
        }
        static void Persistence(string dir)
        {
            var store=new Store(dir);var s=Fresh();
            Acoustics.Hear(s,Acoustics.Encode(Tone(170)),"birinci");Life.Advance(s,150.25);store.Save(s);
            var same=store.Load(new DateTime(s.SavedUtc,DateTimeKind.Utc));
            Check(same.Id==s.Id&&same.Time==s.Time&&same.Seed==s.Seed&&Near(same.Fraction,s.Fraction)&&same.Action==s.Action&&same.Energy==s.Energy&&s.Bowl.SequenceEqual(same.Bowl),"Kapanıştan sonra aynı birey, biyoloji, saat ve eylem sürüyor");
            same.Action=Act.Bakiniyor;var w=Acoustics.Hear(same,Acoustics.Encode(Tone(170)),"ikinci");Check(w.Sessions==2&&same.Sounds.Count==1,"Aynı işitsel örnek sonraki oturumda hatırlanıyor");
            store.Save(same);File.WriteAllText(store.FileName,"<Bird><bozuk");
            var recovered=store.Load(DateTime.UtcNow);Check(recovered.Id==s.Id&&recovered.Sounds[0].Sessions==1,"Bozuk ana kayıt önceki sağlam nesilden kurtarılıyor");
            string oldBackup=File.ReadAllText(store.Backup);store.Save(recovered);
            Check(File.ReadAllText(store.Backup)==oldBackup,"Kurtarmadan sonraki ilk yazma sağlam yedeği koruyor");
            string exported=Path.Combine(dir,"export.xml");store.Export(exported,recovered);
            Check(Store.Read(exported).Id==s.Id,"Dışa aktarım ve geri yükleme aynı şemayı kullanıyor");
            File.WriteAllText(store.FileName,"<Bird><Version>99</Version></Bird>");bool newer=false;
            try{store.Load(DateTime.UtcNow);}catch(NotSupportedException){newer=true;}
            Check(newer&&File.ReadAllText(store.FileName).Contains("99"),"Daha yeni sürüm sessizce değiştirilmiyor");
            store.Forget(Bird.Create());Check(Store.Read(store.FileName).Id!=s.Id&&!File.Exists(store.Backup),"Hafıza silme ana kimliği ve otomatik yedeği kaldırıyor");
        }
        static void Autonomy()
        {
            var a=Fresh();var b=Fresh();
            for(int i=0;i<60;i++)foreach(var s in new[]{a,b}){
                s.Energy=125;s.Water=26;s.Fatigue=.18;s.ExploreNeed=.82;s.Stress=.2;
                s.Mind.Decide(s);s.Mind.Intention=Intent.Play;
                s.ExploreNeed=s==a?.35:.82;s.Mind.Learn(s);
            }
            int playsA=0,playsB=0;
            for(int i=0;i<64;i++)foreach(var s in new[]{a,b}){
                s.Seed=1729+i*257;s.ExploreNeed=.78;s.Mind.Intention=Intent.Look;
                if(s.Mind.Decide(s)==Intent.Play){if(s==a)playsA++;else playsB++;}
            }
            Console.WriteLine("    Aynı 64 durumda oyun seçimi: "+playsA+" / "+playsB);
            Check(playsA>playsB+16,"Aynı beden, ortam ve rastgele tohumda farklı pekiştirme geçmişleri farklı seçimler doğuruyor");
            var social=Fresh();social.Social=.9;social.Energy=122;social.Water=26;
            Life.ObserveBird(social,true);Life.Advance(social,220);
            Check(social.ScreenEncounters==1&&social.Notes.Any(n=>n.Text.Contains("onu izliyor")),"Görülen kuşa sosyal ilgisiyle yöneliyor");
            Life.ObserveBird(social,false);Life.Advance(social,27000);
            Check(!social.HasCompanion&&social.Visits==0&&social.ScreenEncounters==1,"Görsel uyaran olmadan ziyaret oluşmuyor");
            var s2=Fresh();var people=new PeopleMemory();float[] v1=new float[128],v2=new float[128];v1[0]=1;v2[1]=1;
            people.Begin("Bakıcım",true);for(int i=0;i<7;i++)people.Frame(s2,v1,.8);
            var owner=people.Current;Check(owner!=null&&owner.Owner&&owner.Visits==1,"Tanıtılan bakıcı birden fazla eşleşmeyle hatırlanıyor");
            people.Frame(s2,v2,1);Check(people.Current==null,"Bilinmeyen yüz bakıcı olarak tanınmıyor");
            people.Begin("Ziyaretçi",false);for(int i=0;i<7;i++)people.Frame(s2,v2,.8);
            var guest=people.Current;double oldTrust=guest.Trust,ownerTrust=owner.Trust;
            people.Positive(s2);s2.Time+=190;people.Positive(s2);people.NoFace();people.Frame(s2,v2,1);people.Frame(s2,v2,1);people.Frame(s2,v2,1);
            Check(guest!=owner&&guest.Trust>oldTrust&&guest.Visits==2&&owner.Trust==ownerTrust,"Ziyaretçinin yüzü, güveni ve sonraki ziyaretleri ayrı bir ilişkide tutuluyor");
            float[] ambiguous=new float[128];ambiguous[0]=ambiguous[1]=.7071f;people.Frame(s2,ambiguous,1);
            Check(people.Current==null,"İki profile yakın eşleşmede karar belirsiz kalıyor");
            var newcomer=new float[128];newcomer[2]=1;people.AllowNewcomers(true);
            for(int i=0;i<100;i++){s2.Time++;people.Frame(s2,newcomer,1);if(i==12||i==46)people.Positive(s2);}
            Check(s2.People.Count==3&&people.Current!=null&&people.Current.Exchanges>=2,"İzinli yeni konuk uzun etkileşimden sonra kendiliğinden ayrı profil kazanıyor");
            var store=new Store(Path.Combine(Path.GetTempPath(),"Tunek-people-"+Guid.NewGuid().ToString("N")));store.Save(s2);
            var saved=Store.Read(store.FileName);saved.People[0].Unlock();
            Check(saved.People.Count==3&&saved.People[0].Vector!=null&&saved.People[0].Vector[0]==1,"Şifreli kişi profili bu Windows hesabında tekrar açılabiliyor");
        }
        static void LongRun()
        {
            var s=Fresh();var watch=Stopwatch.StartNew();long before=GC.GetTotalMemory(true);
            for(int hour=0;hour<24*7;hour++){
                Life.Fill(s,Food.Pelet);Life.FillWater(s);Life.Advance(s,3600);
            }
            long delta=GC.GetTotalMemory(true)-before;
            Check(s.Time==604800&&s.Notes.Count<=100&&s.Traces.Count<=24&&delta<16*1024*1024,"7 sanal günde izler, günlük ve yönetilen motor belleği sınırlı");
            Console.WriteLine("    Motor: "+watch.ElapsedMilliseconds+" ms, canli bellek farki "+delta+" bayt; "+s.DropCount+" bosaltim.");
        }
        [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(System.Drawing.Point pt);
        static void Snap(FrameworkElement element,string path)
        {
            var image=new RenderTargetBitmap((int)element.ActualWidth,(int)element.ActualHeight,96,96,PixelFormats.Pbgra32);
            image.Render(element);var png=new PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));
            using(var f=File.Create(path))png.Save(f);
        }
        static async Task ScreenRecovery()
        {
            var sense=new ScreenSense();var bird=Fresh();var waits=new List<int>();int attempts=0,blanks=0;
            using(var cancel=new System.Threading.CancellationTokenSource()){
                var hit=new ParrotSight{Bounds=new System.Drawing.Rectangle(2070,110,80,95)};
                await sense.WatchFrames(token=>{
                    attempts++;
                    if(attempts==3||attempts==4)throw new System.ComponentModel.Win32Exception(5);
                    return Task.FromResult(new[]{hit});
                },seen=>{
                    if(!sense.HasFrame){
                        blanks++;bird.Attention.ScreenUnavailable(bird);
                        if(seen||sense.Visible.Length!=0||bird.Attention.Search(bird,bird.Time)!=0)throw new Exception("Eksik ekran karesi");
                    }else{
                        if((attempts==1||attempts==5)&&seen)throw new Exception("Aralığın üzerinden iz birleştirildi");
                        Life.ObserveBird(bird,seen);
                    }
                },(ms,token)=>{
                    waits.Add(ms);if(attempts==6)cancel.Cancel();return Task.FromResult(0);
                },cancel.Token);
            }
            Check(blanks==1&&waits.SequenceEqual(new[]{1800,1800,1800,3600,1800,1800})
                &&sense.HasFrame&&sense.Seen&&bird.ScreenEncounters==2,"Geçici ekran erişim hatasında gözlem bekliyor ve yeni karelerle kendiliğinden geri dönüyor");
        }
        static async Task SyntheticSensors()
        {
            await ScreenRecovery();
            if(FaceDetector.IsSupported){
                var detector=await WinTask.Run(FaceDetector.CreateAsync());
                await MovingPortrait(detector);
                using(var blank=new SoftwareBitmap(BitmapPixelFormat.Gray8,160,120)){
                    var faces=await WinTask.Run(detector.DetectFacesAsync(blank));
                    Check(faces.Count==0,"Windows yüz algılayıcısı boş sentetik karede yüz bildirmiyor");
                }
            }else Console.WriteLine("SKIP Bu sistemde Windows yüz algılayıcısı desteklenmiyor.");
            using(var faceModel=new FaceModel())using(var bitmap=new SoftwareBitmap(BitmapPixelFormat.Bgra8,128,128)){
                var v=faceModel.Feature(bitmap,new BitmapBounds{X=8,Y=8,Width=112,Height=112});
                Check(v.Length==128&&v.All(x=>!Single.IsNaN(x)),"Windows ML yüz modeli sentetik kareden 128 bileşenli öznitelik üretiyor");
            }
            Check(Acoustics.Encode(new short[16000])==null,"Sessizlik ses hafızasına işlenmiyor");
            Check(Acoustics.Encode(Tone(200))!=null,"Sentetik ses mikrofonla aynı kodlayıcıdan geçiyor");
            using(var model=new BirdRecognizer(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","mobilenetv2-12.onnx")))
            using(var stream=typeof(Checks).Assembly.GetManifestResourceStream("Tunek.GreyAtlas"))
            using(var atlas=new System.Drawing.Bitmap(stream))
            using(var pose=atlas.Clone(new System.Drawing.Rectangle(50,10,450,460),System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            using(var blank=new System.Drawing.Bitmap(224,224)){
                double positive=model.Probability(pose),negative=model.Probability(blank);
                Console.WriteLine("    Papağan / boş alan skoru: "+positive.ToString("F3")+" / "+negative.ToString("F3"));
                Check(positive>=.6&&negative<.3,"Yerel Windows ML modeli gerçekçi jako görselini ve boş alanı ayırıyor");
                using(var desktop=new System.Drawing.Bitmap(1024,640))
                using(var detector=new BirdDetector(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets"))){
                    MultipleBirds(detector,pose);
                    var rect=new System.Drawing.Rectangle(590,205,172,174);
                    using(var g=System.Drawing.Graphics.FromImage(desktop)){g.Clear(System.Drawing.Color.Beige);g.DrawImage(pose,rect);}
                    var found=await Task.Run(()=>detector.Find(desktop,System.Threading.CancellationToken.None));
                    Check(found.HasValue&&found.Value.IntersectsWith(rect),"İşaretlenmemiş masaüstü görüntüsünde küçük papağanı kendi konumlandırıyor");
                    var sense=new ScreenSense();sense.Observe(found);Check(!sense.Seen,"Tek kare karşılaşma ilan etmiyor");
                    sense.Observe(found);Check(sense.Seen,"Ardışık iki tanıma görsel karşılaşma başlatıyor");
                    sense.Observe(null);sense.Observe(null);Check(!sense.Seen,"Papağan kaybolunca izleme sonlanıyor");
                    ScreenSense.Mask(desktop,new System.Drawing.Rectangle(0,0,1024,640),new[]{rect});
                    Check(!(await Task.Run(()=>detector.Find(desktop,System.Threading.CancellationToken.None))).HasValue,"Kendi penceresi maskelendiğinde ekranda kuş algılanmıyor");
                    sense.Stop();Check(!sense.Active,"Ekran algısı kapanıyor");
                }
            }
        }
        static void PoseAt(Bird bird,double progress)
        {
            double at=progress*bird.Duration;bird.Elapsed=(int)at;bird.Fraction=at-bird.Elapsed;bird.Time=200+bird.Elapsed;
        }
        static void DigitGeometry(){
            var foot=new FootPose{X=.18,RemoteX=.18,RemoteWeight=1};
            foreach(double grip in new[]{0.0,.25,.5,.75,1.0})for(int digit=0;digit<4;digit++){
                double shortest=double.PositiveInfinity,longest=0;
                foot.Grip=grip;
                foreach(double radius in new[]{.025,.055,.085,.16,.28}){
                    foot.RemoteRadius=radius;
                    var previous=foot.Palm;double length=0;
                    double centreY=previous.Y-.020-radius,centreZ=PerchSurface.CentreZ(foot.X);
                    foreach(double u in new[]{.28,.57,.79,.94,1.0}){
                        var next=foot.Toe(digit,u);length+=(next-previous).Length;
                        for(int i=0;i<=16;i++){
                            var p=previous+(next-previous)*(i/16.0);
                            double y=p.Y-centreY,z=p.Z-centreZ;
                            if(y*y+z*z<radius*radius)throw new Exception("Parmak ekseni dala gömüldü");
                        }
                        previous=next;
                    }
                    shortest=Math.Min(shortest,length);longest=Math.Max(longest,length);
                }
                if(longest>shortest*1.10)throw new Exception("Dal çapı parmağı uzattı");
            }
            Check(true,"Beş dal çapında parmak boyu ve kısmi kavramada yüzey teması korunuyor");
        }
        static void MotionChecks()
        {
            DigitGeometry();
            var bird=Fresh();var motion=new BirdMotion();
            motion.Sample(bird,0,false);
            foreach(var foot in motion.Feet)for(int d=0;d<4;d++)for(int k=1;k<=10;k++){
                double gap=PerchSurface.RadialError(foot.Toe(d,k/10.0));
                if(gap<.009||gap>.016)throw new Exception("Parmak ve dal yüzeyi arasında boşluk");
            }
            Check(true,"Sekiz parmak aynı dalın ön ve arka yüzüne sarılıyor");
            bird.Action=Act.Yuruyor;bird.Target=Place.Yemlik;bird.Duration=8;double last0=double.NaN,last1=double.NaN;
            int samples=0;for(int j=0;j<=200;j++){
                PoseAt(bird,j/201.0);motion.Sample(bird,j/25.0,true);
                if(j>0&&motion.Feet[0].Lift>.001&&Near(last1,motion.Feet[1].X))samples++;
                if(j>0&&motion.Feet[1].Lift>.001&&Near(last0,motion.Feet[0].X))samples++;
                last0=motion.Feet[0].X;last1=motion.Feet[1].X;
            }
            Check(samples>120,"Adımlar arasında yük taşıyan ayak dalda sabit kalıyor");
            bird.Action=Act.Ucuyor;bird.Duration=5;
            PoseAt(bird,.47);motion.Sample(bird,2,true);
            Check(motion.Feet.All(f=>f.Lift>.45&&f.Grip<.02)&&motion.Spread>.95,"Uçuşta ayaklar toplanıyor ve kanatlar açılıyor");
            PoseAt(bird,.90);motion.Sample(bird,4.5,true);
            Check(motion.Feet[0].Grip>motion.Feet[1].Grip&&motion.Feet.All(f=>f.Lift<.001),"Konarken iki ayak sırayla yük alıp parmaklarını kapatıyor");
            FlightAndGaze();
        }
        static BirdMotion FacePose(Bird b,GazeMotion gaze,double time){
            var m=new BirdMotion();m.Sample(b,time,false);gaze.Update(b,m,time);return m;
        }
        static void FlightAndGaze(){
            WingFollicleMesh();
            var bird=Fresh();bird.Id="b7e9ae22-5d1d-4046-95e3-7d39056b8bfd";bird.Action=Act.Ucuyor;bird.Duration=2;bird.Target=Place.Suluk;
            var m=new BirdMotion();var wing=new FeatherWing(1);
            PoseAt(bird,0);m.Sample(bird,200,false);wing.Update(m);
            double folded=wing.Model.Bounds.SizeX;
            double maxWidth=0,lag=0;bool advanced=false,delayed=false;
            for(int j=6;j<75;j++){
                PoseAt(bird,j/100.0);m.Sample(bird,bird.Time+bird.Fraction,false);wing.Update(m);
                maxWidth=Math.Max(maxWidth,wing.Model.Bounds.SizeX);lag=Math.Max(lag,Math.Abs(m.Beat-m.HandBeat));
                advanced|=m.Beat-m.HandBeat>8;delayed|=m.HandBeat-m.Beat>8;
            }
            Check(maxWidth>folded*2&&lag>17&&advanced&&delayed,"Uçuşta gerçek kanat geometrisi açılıyor ve el kanadı vuruş yönü değiştikçe omuzu gecikmeyle izliyor");
            var tail=new TailFeathers();var identity=System.Windows.Media.Media3D.Matrix3D.Identity;
            PoseAt(bird,0);m.Sample(bird,200,false);tail.Pose(m,identity);double closed=tail.Model.Bounds.SizeX;
            PoseAt(bird,.88);m.Sample(bird,201.76,false);tail.Pose(m,identity);
            Check(m.Brake>.95&&m.Fan>.80&&m.Spread>.99&&tail.Model.Bounds.SizeX>closed*1.7,"İniş frenlemesinde kuyruk ve telekler açık kalıyor");
            PoseAt(bird,1);m.Sample(bird,202,false);wing.Update(m);tail.Pose(m,identity);
            Check(Near(wing.Model.Bounds.SizeX,folded)&&Near(tail.Model.Bounds.SizeX,closed),"Temastan sonra kanat ve kuyruk katlanmış biçimine dönüyor");
            var upperLeft=CameraSense.FaceDirection(new BitmapBounds{X=40,Y=40,Width=80,Height=100},640,480);
            var lowerRight=CameraSense.FaceDirection(new BitmapBounds{X=500,Y=300,Width=80,Height=100},640,480);
            Check(upperLeft.X>0&&lowerRight.X<0&&upperLeft.Y>0&&lowerRight.Y<0,"Kamera kutusu yatayda aynalanarak ve yüksekliği korunarak bakış hedefine dönüşüyor");
            bird.Action=Act.Bakiniyor;bird.PersonSeen=true;bird.FaceArea=.08;bird.PersonTrust=.65;bird.OwnerVisible=true;
            var gaze=new GazeMotion();BirdMotion left=null,right=null;
            for(int j=0;j<=60;j++){
                bird.FaceX=j<30?-.70:.70;bird.FaceY=j<30?.5:-.5;
                var pose=FacePose(bird,gaze,j/25.0);if(j==26)left=pose;if(j==60)right=pose;
            }
            Check(right.HeadTurn>left.HeadTurn+20&&right.HeadTilt>left.HeadTilt+6&&right.EyeX>left.EyeX,"Aynı yüzün sağa ve aşağı hareketi hem göze hem başa yansıyor");
            var known=new GazeMotion();var guest=new GazeMotion();BirdMotion a=null,b=null;
            bird.FaceX=0;bird.FaceY=0;
            for(int j=0;j<=22;j++){
                bird.OwnerVisible=true;bird.PersonTrust=.62;a=FacePose(bird,known,j*.04);
                bird.OwnerVisible=false;bird.PersonTrust=0;b=FacePose(bird,guest,j*.04);
            }
            Check(a.Pitch>b.Pitch+3&&Math.Abs(a.HeadRoll)>Math.Abs(b.HeadRoll)+2&&a.FeatherLift>b.FeatherLift,"Aynı konumdaki tanıdık ve yabancı yüzde duruş, ense ve baş eğimi ayrışıyor");
            bird.PersonSeen=false;for(int j=23;j<92;j++)b=FacePose(bird,guest,j*.04);
            Check(Math.Abs(b.EyeX)+Math.Abs(b.HeadRoll)<.002,"Yüz kaybolunca bakış çevreye geri dönüyor");
            bird.Action=Act.Uyuyor;bird.PersonSeen=true;b=FacePose(bird,guest,3.8);
            Check(b.Blink==1&&b.EyeX==0&&b.HeadRoll==0,"Uykuda göz kapakları kapanıyor ve kamera başı yönlendirmiyor");
            bird.Action=Act.Ucuyor;PoseAt(bird,.83);b=FacePose(bird,guest,201.66);
            Check(b.EyeX==0&&b.HeadRoll==0&&b.Spread>.99,"Son yaklaşmada görünen yüz iniş yönünü değiştirmiyor");
            bird.Action=Act.Bakiniyor;bird.PersonSeen=false;bird.Time=280;Life.ObservePerson(bird,true,true,.62);
            Check(bird.Mind.LastChoice==280&&bird.NextSocialNotice>280,"Bakıcıyı tanıdığında davranış motoru ihtiyaçlarıyla birlikte yeni durumu değerlendiriyor");
        }
        static void RenderScene(string dir,bool preview)
        {
            EyelidChecks();
            var scene=new AviaryScene{Width=980,Height=536};
            var size=new Size(980,536);scene.Measure(size);scene.Arrange(new Rect(size));scene.UpdateLayout();
            var bird=Fresh();scene.Pose(bird);Snap(scene,Path.Combine(dir,"habitat.png"));
            Check(scene.ClosestStation(-500,Place.Tunek)==Place.Yemlik&&scene.ClosestStation(1500,Place.Tunek)==Place.Suluk,
                "Diğer kuşun ekran konumu dal üzerindeki en yakın ulaşılabilir yana çevriliyor");
            var centre=new System.Windows.Media.Media3D.Point3D(AviaryGeometry.WorldX(Life.X(Place.Tunek)),.58,0);
            scene.SetCamera(centre,4.15,10,9);Snap(scene,Path.Combine(dir,"portre.png"));
            scene.SetCamera(new System.Windows.Media.Media3D.Point3D(0,1.27,0),6.32,0,13);
            bool water=false,food=false;
            for(int y=265;y<536&&!(water&&food);y+=5)for(int x=36;x<938;x+=6){var target=scene.BowlAt(new Point(x,y));water|=target==Place.Suluk;food|=target==Place.Yemlik;}
            Check(water&&food,"Sahne geometrisinde yemlik ve suluk ayrı ayrı bulunabiliyor");
            var transparent=new RenderTargetBitmap(980,536,96,96,PixelFormats.Pbgra32);
            transparent.Render(scene);var corner=new byte[4];transparent.CopyPixels(new Int32Rect(1,1,1,1),corner,4,0);
            Check(corner[3]==0,"Katmanlı pencerenin boş köşesi tamamen saydam");
            VisibleBowls(scene,bird);
            if(!preview)return;
            CloseViews(dir);DailyChoices(dir);
            string sequence=Path.Combine(dir,"motion");Directory.CreateDirectory(sequence);
            int index=0;
            foreach(var action in new[]{Act.Yuruyor,Act.Ucuyor}){
                bird.Station=action==Act.Yuruyor?Place.Tunek:Place.Yemlik;bird.Target=action==Act.Yuruyor?Place.Yemlik:Place.Suluk;
                bird.Action=action;bird.Duration=action==Act.Yuruyor?4:2;
                int frames=bird.Duration*20+1;
                for(int i=0;i<frames;i++){PoseAt(bird,i/(double)(frames-1));if(action==Act.Ucuyor)bird.Time+=4;scene.Pose(bird);Snap(scene,Path.Combine(sequence,(index++).ToString("D3")+".png"));}
            }
        }
        static void CloseViews(string dir)
        {
            var scene=new AviaryScene{Width=1040,Height=760};var size=new Size(1040,760);
            scene.Measure(size);scene.Arrange(new Rect(size));scene.UpdateLayout();
            var perched=Fresh();var perchPose=new BirdMotion();
            perched.Time=3599;perched.Fraction=.36;perched.Action=Act.Bakiniyor;perched.Duration=18;
            perched.Mind.Feathers.Wear[6]=1;
            string moult=Path.Combine(dir,"moult");Directory.CreateDirectory(moult);
            for(int i=0;i<78;i++){
                perchPose.Sample(perched,perched.Time+perched.Fraction,false);
                scene.SetCamera(new Point3D(perchPose.X,perchPose.Height+.55,0),2.85,-36,10);
                scene.Pose(perched);Snap(scene,Path.Combine(moult,i.ToString("D3")+".png"));
                Life.Advance(perched,1.0/25);
            }
            Check(perched.Mind.Feathers.Replacements==1,"Yakın planda tek doğal kök geçişi görülüyor");
            var bird=Fresh();bird.Action=Act.Ucuyor;bird.Duration=2;bird.Station=Place.Yemlik;bird.Target=Place.Suluk;
            string close=Path.Combine(dir,"flight");Directory.CreateDirectory(close);
            var m=new BirdMotion();
            for(int i=0;i<62;i++){
                double progress=Math.Min(1,i/50.0);PoseAt(bird,progress);
                if(i>50){bird.Action=Act.Bakiniyor;bird.Station=bird.Target;bird.Fraction=(i-50)/25.0;}
                m.Sample(bird,bird.Time+bird.Fraction,false);
                scene.SetCamera(new System.Windows.Media.Media3D.Point3D(m.X,m.Height+.87,0),4.25,24,14);
                scene.Pose(bird);Snap(scene,Path.Combine(close,i.ToString("D3")+".png"));
            }
            string landing=Path.Combine(dir,"landing");Directory.CreateDirectory(landing);
            bird.Action=Act.Ucuyor;bird.Station=Place.Yemlik;bird.Target=Place.Suluk;
            for(int i=0;i<66;i++){
                double progress=Math.Min(1,.61+i/150.0);PoseAt(bird,progress);
                if(i>58){bird.Action=Act.Bakiniyor;bird.Station=bird.Target;bird.Fraction=(i-58)/75.0;}
                m.Sample(bird,bird.Time+bird.Fraction,false);
                scene.SetCamera(new System.Windows.Media.Media3D.Point3D(m.X,m.Height+.75,0),3.64,12,10);
                scene.Pose(bird);Snap(scene,Path.Combine(landing,i.ToString("D3")+".png"));
            }
            bird=Fresh();bird.Id="closeup";bird.Action=Act.Bakiniyor;bird.Station=Place.Tunek;
            scene.SetCamera(new System.Windows.Media.Media3D.Point3D(AviaryGeometry.WorldX(Life.X(bird.Station))+.18,1.10,.10),1.90,6,7);
            var attention=Path.Combine(dir,"look");Directory.CreateDirectory(attention);
            for(int i=0;i<110;i++){
                bird.Time=320+i/25;bird.Fraction=(i%25)/25.0;
                bird.PersonSeen=i>=12&&i<90;bird.OwnerVisible=bird.PersonSeen&&i>=26;
                bird.PersonTrust=bird.OwnerVisible?.52:0;bird.FaceArea=bird.PersonSeen?.09:0;
                bird.FaceX=-.65+1.3*AviaryGeometry.Smooth(.34,.66,i/109.0);bird.FaceY=.2;
                scene.Pose(bird);Snap(scene,Path.Combine(attention,i.ToString("D3")+".png"));
            }
        }
        static async Task Soak()
        {
            var s=Fresh();var scene=new AviaryScene{Width=490,Height=268};
            var size=new Size(490,268);scene.Measure(size);scene.Arrange(new Rect(size));scene.UpdateLayout();
            var target=new RenderTargetBitmap(490,268,96,96,PixelFormats.Pbgra32);
            var animation=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};
            int drawn=0,updates=0;
            animation.Tick+=delegate{
                Life.Advance(s,1);scene.Pose(s);updates++;
                if(updates%5==1){target.Clear();target.Render(scene);drawn++;}
            };
            animation.Start();
            try{
                await Task.Delay(5000);
                using(var p=Process.GetCurrentProcess()){
                    long mem=p.PrivateMemorySize64;int handles=p.HandleCount;
                    await Task.Delay(60000);p.Refresh();
                    Console.WriteLine("    60 s GUI: private MiB "+mem/1048576+" -> "+p.PrivateMemorySize64/1048576+", handles "+handles+" -> "+p.HandleCount+", updates "+updates+", readbacks "+drawn);
                    Check(p.PrivateMemorySize64-mem<120L*1048576&&p.HandleCount-handles<80&&updates>500&&drawn>100,"Gerçek 3B sahne 60 saniye çalışırken bellek, tanıtıcılar ve hareket saati izleniyor");
                }
            }finally{animation.Stop();}
        }
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int GetWindowStyle(IntPtr window,int index);
        static void Desktop(string dir,bool soak,bool preview)
        {
            InterruptionChecks(dir);
            RoomSetupChecks();SharedGeometry(dir);RoomFlightChecks(dir,Environment.GetCommandLineArgs().Contains("--room-preview"));
            CervicalChecks(dir,Environment.GetCommandLineArgs().Contains("--neck-preview"));
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            Exception failure=null;
            using(var host=new Host(Path.Combine(dir,"ui"),null,false)){
                app.Dispatcher.BeginInvoke(new Action(async delegate{
                    try{
                        Check(!host.Camera.Active&&!host.Ear.Active&&!host.ScreenSense.Active&&!host.Habitat.IsVisible,"Açılış onayı gelmeden cihazlar ve papağan kapalı");
                        var habitatHandle=new WindowInteropHelper(host.Habitat).EnsureHandle();
                        const int passiveLayer=0x08000000|0x00080000|0x20;
                        Check((GetWindowStyle(habitatHandle,-20)&passiveLayer)==passiveLayer,
                            "Masaüstü penceresinde Windows fareyi alttaki uygulamaya geçiriyor ve odağı koruyor");
                        var now=DateTime.UtcNow;var stale=now.AddSeconds(-4);
                        Check(Presence.Ready(true,true,true,now,now,now)
                            &&!Presence.Ready(false,true,true,now,now,now)&&!Presence.Ready(true,false,true,now,now,now)
                            &&!Presence.Ready(true,true,false,now,now,now)&&!Presence.Ready(true,true,true,stale,now,now)
                            &&!Presence.Ready(true,true,true,now,stale,now),"Görünürlük için iki izinli ve güncel akış birlikte zorunlu");
                        foreach(double factor in new[]{1.0,1.25,1.5,2.0,3.0})foreach(var area in new[]{new System.Drawing.Rectangle(-1920,70,1920,1040),new System.Drawing.Rectangle(0,-600,320,240)})
                            if(!area.Contains(Habitat.Fit(area,factor)))throw new Exception("DPI sınırı");
                        Check(true,"Negatif monitör başlangıcı, dar ekran ve beş DPI ölçeğinde sınır hesabı");
                        MotionChecks();RenderScene(dir,preview);await SyntheticSensors();if(soak)await Soak();
                    }catch(Exception e){failure=e;}finally{host.Quit();}
                }));app.Run();
            }
            if(failure!=null)throw failure;
        }
        [STAThread] public static int Main(string[] args)
        {
            try{Console.OutputEncoding=System.Text.Encoding.UTF8;
                if(args.Contains("--waking-study")){RunWakingStudy(args[0]);return 0;}
                CarePanelChecks(Path.Combine(args[0],"bakim"));VitalChecks(Path.Combine(args[0],"yasam"));FoodSecurity();FeatherFeedback(Path.Combine(args[0],"telek"));MotorLearning(Path.Combine(args[0],"hareket"));WordChecks(args);ObjectWithoutSpeech(Path.Combine(args[0],"gorsel-zaman"));PeerExperience();IdentityAndVoice(args[0],args);LearnedSocialDecisions(args[0]);PerchAndFloor();VoluntaryFlightAndFeeding();Metabolism();ClockAndMemory();Autonomy();Cognition(Path.Combine(args[0],"ogrenme"));Persistence(Path.Combine(args[0],"kayit"));LongRun();Desktop(args[0],args.Contains("--soak"),args.Contains("--preview"));
                Console.WriteLine(passed+" kontrol gecti. "+args[0]);return 0;}
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
