using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static FeatherContact.Sample Shoulder(int side,double y,double gap,double spread=0){
            double x=GreyMesh.Data.Profile.At(side,y,-.068)+gap;
            return FeatherContact.At(new Point3D(side*x,y,-.068),spread);
        }
        static Bird ContactTrial(int fps,int side,bool moving,bool interrupt=false){
            var b=Fresh();var f=b.Mind.Feathers;
            b.Action=Act.Taranıyor;b.Duration=FeatherSense.CareSeconds;b.Time=100;
            f.ContactSide=side<0?1:0; // Deliberately request the opposite side.
            for(int j=0;j<2;j++)f.Displacement[j]=f.Afferent[j]=.78;
            f.Begin();
            for(int i=0;i<=5*fps;i++){
                double t=(double)i/fps;
                double y=.612+(moving?.025*Math.Min(1.6,Math.Max(0,t-1.2)):0);
                if(!interrupt||t<1.3||t>1.7){
                    f.Contact.Observe(t,Shoulder(side,y,t>1&&t<=3?-.006:.09));
                    f.Contact.Observe(t,Shoulder(-side,.65,-.006)); // same timestamp
                }
                if(i>0&&i%fps==0){
                    b.Time++;f.Tick(b);b.Elapsed++;
                    if(i==3*fps){
                        int w=side<0?0:1;
                        bool pressure=interrupt?f.Pressure[w]>.36&&f.Pressure[w]<.5:f.Pressure[w]>.5;
                        Check(pressure&&(moving?f.Slip[w]>.2:f.Slip[w]==0)&&f.Pressure[1-w]==0,
                            "Sabit temasta basınç sürüyor, kayma yalnızca yüklü yol boyunca oluşuyor · "+fps+" / "+side);
                    }
                }
            }
            return b;
        }
        static void FollicleAndContact(){
            int paths=0;
            foreach(int wing in new[]{0,1})foreach(int changed in new[]{0,1,2,3})
            foreach(bool shed in new[]{false,true})foreach(int hour in new[]{2,3,4}){
                var b=Fresh();var f=b.Mind.Feathers;var baseline=Fresh();var refSense=baseline.Mind.Feathers;
                b.Time=3600-hour;baseline.Time=100;
                for(int side=0;side<2;side++){
                    f.Displacement[side]=f.Afferent[side]=refSense.Displacement[side]=refSense.Afferent[side]=.45;
                    if((changed&(1<<side))==0)continue;
                    if(shed)f.Wear[side*FeatherSense.Primaries]=1;
                    else f.Length[side*FeatherSense.Primaries]=.4;
                }
                for(int i=0;i<=90;i++){
                    double time=i*.1;
                    bool loaded=i>10&&i<30||i>60&&i<80;
                    var point=FeatherPoint(wing,.63,loaded?.7:0);
                    f.Contact.Observe(time,point);refSense.Contact.Observe(time,point);
                    if(i==0||i%10!=0)continue;
                    b.Time++;baseline.Time++;f.Tick(b);refSense.Tick(baseline);
                    if(i<40)continue;
                    bool affected=(changed&(1<<wing))!=0;
                    long expected=refSense.TouchPrediction[wing].Bouts-(affected?1:0);
                    if(f.TouchPrediction[wing].Bouts!=expected||f.TouchPrediction[1-wing].Bouts!=0||!f.Valid()||
                        !affected&&f.TouchPrediction[wing].HoldWeight!=refSense.TouchPrediction[wing].HoldWeight)
                        throw new Exception("Saat başındaki folikül sinyali ayrı kanadın temas belleğini etkiledi · "+wing+" / "+changed);
                }
                if(refSense.TouchPrediction[wing].Bouts!=2)throw new Exception("Karşılaştırma dizisinde iki temas bekleniyordu");
                for(int side=0;side<2;side++){
                    double length=f.Length[side*FeatherSense.Primaries];
                    bool changedHere=(changed&(1<<side))!=0;
                    if(!changedHere&&length!=1||changedHere&&(shed?length!=0:!(length>.4&&length<1)))
                        throw new Exception("Beklenen tüy değişimi gerçekleşmedi");
                }
                paths++;
            }
            Check(paths==48,"48 dizide tüy büyümesi veya düşmesi yalnız aynı kanadın karışan temas sonucunu kesiyor, sonraki temas öğrenilebiliyor");
        }
        static void MeasuredFeathers(string dir){
            FollicleAndContact();
            CurvedTractChecks();
            SweptTractChecks();
            DirectCompressionChecks();
            TractEdgeChecks();
            ShoulderRidges();
            ShoulderArcChecks();
            ShoulderBoutChecks();
            FeatherGapChecks();
            FeatherLagChecks();
            FeatherResponseChecks(Path.Combine(dir,"tuy-kayma"));
            var hold=ContactTrial(25,-1,false);var slide=ContactTrial(25,-1,true);
            var mirror=ContactTrial(60,1,true);var lost=ContactTrial(25,1,true,true);
            var h=hold.Mind.Feathers;var f=slide.Mind.Feathers;var r=mirror.Mind.Feathers;
            Check(h.Displacement[0]>.7799&&f.Displacement[0]<.70&&f.Displacement[1]>.7799&&
                r.Displacement[1]<.70&&r.Displacement[0]>.7799,"Gaga hedefinin ters tarafında ölçülen sürtünme yalnızca değdiği kanadı etkiliyor");
            foreach(int side in new[]{-1,1}){
                double length=0;var previous=Shoulder(side,.612,-.006).Tip;
                for(int i=1;i<=400;i++){
                    var point=Shoulder(side,.612+.04*i/400,-.006).Tip;
                    length+=(point-previous).Length;previous=point;
                }
                double strain=side<0?f.Displacement[0]:r.Displacement[1];
                Check(Math.Abs(strain-.78*Math.Exp(-3.2*length))<.00001,"Tüydeki değişim o omzun ölçülen yüzey mesafesine uyuyor · "+side);
            }
            var pred=f.TouchPrediction[0];
            Check(pred.Bouts==1&&pred.SlideWeight>0&&pred.HoldWeight>0&&f.TouchPrediction[1].Bouts==0&&
                h.TouchPrediction[0].Bouts==1&&Math.Abs(h.TouchPrediction[0].HoldWeight)<.00001&&
                h.TouchPrediction[0].SlideWeight==0&&lost.Mind.Feathers.TouchPrediction[1].Bouts==0,
                "Tek temasta tek sinaptik güncelleme yapılıyor, kesilen karşılaşma öğrenilmiyor");
            Check(slide.Seed==Fresh().Seed&&slide.Action==Act.Taranıyor&&slide.Mind.Intention==Fresh().Mind.Intention&&
                slide.VocalMotif==0&&slide.LastPractice==Fresh().LastPractice,"Duyu devresi seçime, sese, süreye ve rastgele sayı üretecine dokunmuyor");
            var sensor=new FeatherContact();
            sensor.Observe(0,Shoulder(1,.62,-.006));sensor.Observe(.04,Shoulder(-1,.64,-.006));
            sensor.Observe(.8,Shoulder(-1,.65,-.006));sensor.Observe(.84,Shoulder(-1,.61,-.006,1));
            Check(sensor.Take(0).Travel==0&&sensor.Take(1).Travel==0&&Shoulder(-1,.64,-.10).Pressure==0&&
                Shoulder(1,.64,.03).Pressure==0,"Taraf atlaması, kayıp kare, açık kanat ve yüzey dışı nokta temas yolu oluşturmuyor");
            var still=Fresh();var sf=still.Mind.Feathers;sf.Displacement[0]=sf.Afferent[0]=.75;
            still.Action=Act.Taranıyor;still.Duration=FeatherSense.CareSeconds;
            for(int i=0;i<22;i++){
                still.Elapsed=i;still.Time++;
                sf.Contact.Observe(i,Shoulder(-1,.63,.08));sf.Tick(still);
            }
            Check(sf.Displacement[0]>.7499&&sf.Pressure[0]==0&&sf.TouchPrediction[0].Bouts==0,
                "Gaga uzaktayken bakım hedefi tek başına tüyü düzeltmiyor");
            var store=new Store(Path.Combine(dir,"temas"));store.Save(slide);
            var copy=Store.Read(store.FileName).Mind.Feathers;
            Check(copy.Pressure.SequenceEqual(f.Pressure)&&copy.TouchPrediction[0].Bouts==1&&
                Near(copy.TouchPrediction[0].SlideWeight,pred.SlideWeight)&&!copy.Contact.Tracking,
                "Öğrenilmiş temas ağırlıkları saklanıyor, yeniden başlatma aralığı sürtünme sayılmıyor");
            var doc=XDocument.Load(store.FileName);var node=doc.Root.Element("Mind").Element("Feathers");
            foreach(string key in new[]{"Pressure","Slip","TouchPrediction"})node.Element(key).Remove();
            string file=Path.Combine(dir,"temas-oncesi.xml");doc.Save(file);
            var legacy=Store.Read(file).Mind.Feathers;
            Check(legacy.Valid()&&legacy.TouchPrediction.All(v=>v.Bouts==0)&&legacy.Afferent.SequenceEqual(f.Afferent),
                "Önceki duyu geçmişi korunuyor ve eski kayda yapay temas deneyimi eklenmiyor");
            double min=Double.MaxValue,max=0;
            foreach(int fps in new[]{15,25,60,120}){
                var b=Fresh();var gaze=new GazeMotion();var neck=new CervicalMotor();var m=new BirdMotion();
                var contact=b.Mind.Feathers.Contact;b.Duration=FeatherSense.CareSeconds;
                b.Mind.Feathers.ContactSide=1;b.PersonSeen=true;b.FaceArea=.17;
                for(int i=0;i<=23*fps;i++){
                    double t=i/(double)fps;b.Time=100+Math.Floor(t);b.Fraction=t-Math.Floor(t);
                    b.Elapsed=Math.Max(0,(int)t-1);b.Action=i<fps?Act.Bakiniyor:Act.Taranıyor;
                    m.Sample(b,100+t,false);neck.Body(m,100+t);gaze.Update(b,m,100+t);neck.Head(m,b);
                    contact.Observe(t,FeatherContact.At(FeedingPose.LocalTip(m),m.Spread));
                }
                var actual=contact.Take(1);
                if(actual.Load<3||contact.Take(0).Travel!=0)throw new Exception("Kanat temas geometrisi");
                min=Math.Min(min,actual.Travel);max=Math.Max(max,actual.Travel);
            }
            Console.WriteLine("    15/25/60/120 kare/sn · basınç ağırlıklı yol {0:F5}–{1:F5}",min,max);
            Check(min>.25&&max/min<1.025,"Farklı kare hızlarında aynı boyun dönüşünün temas yolu yüzde 2,5 içinde kalıyor");
        }
        static void SweptTractChecks(){
            foreach(int side in new[]{-1,1}){
                var start=Shoulder(side,.625,.026).Tip;
                var end=Shoulder(side,.645,-.05).Tip;
                Func<int,double,FeatherContact.Reading> sweep=(steps,seconds)=>{
                    var sensor=new FeatherContact();
                    for(int i=0;i<=steps;i++){
                        double t=(double)i/steps;
                        sensor.Observe(t*seconds,FeatherContact.At(start+t*(end-start),0));
                    }
                    return sensor.Take(side<0?0:1);
                };
                var coarse=sweep(1,.08);var reference=sweep(512,.08);
                Check(FeatherContact.At(start,0).Pressure==0&&FeatherContact.At(end,0).Pressure==0&&
                    reference.Load>.01&&reference.Travel>.004&&Math.Abs(coarse.Load-reference.Load)<.002*reference.Load&&
                    Math.Abs(coarse.Travel-reference.Travel)<.003*reference.Travel,
                    "İki yüksüz örnek arasındaki kısa temas yoğun ölçümle uyuşuyor · "+side);
                var gap=sweep(1,.5);
                Check(gap.Load==0&&gap.Travel==0,"Kayıp zaman aralığı omuzda hissedilmiş sayılmıyor · "+side);
            }
        }
        static void DirectCompressionChecks(){
            int cases=0;
            foreach(int side in new[]{-1,1})foreach(double y in new[]{.60,.632,.728})
            foreach(var depths in new[]{new[]{-.057,.041},new[]{-.036,.013},new[]{.018,.0243},new[]{.0221,.0243}})
            foreach(bool reversed in new[]{false,true}){
                double start=depths[reversed?1:0],end=depths[reversed?0:1];
                Func<double,FeatherContact.Sample> sample=gap=>Shoulder(side,y,gap);
                // Independent high-resolution reference to the pressure at
                // each position along a uniform inward or outward stroke.
                double mean=0;const int n=2048;
                for(int i=0;i<n;i++)mean+=sample(start+(i+.5)*(end-start)/n).Pressure/n;
                foreach(int frames in new[]{1,3,11}){
                    const double duration=.12;var sensor=new FeatherContact();
                    for(int i=0;i<=frames;i++)sensor.Observe(duration*i/frames,sample(start+(end-start)*i/frames));
                    var measured=sensor.Take(side<0?0:1);
                    if(Math.Abs(measured.Load-mean*duration)>2e-7||measured.Travel!=0)
                        throw new Exception("Dik baskının süresi ara kare sayısıyla değişti · "+side+" / "+y+" / "+start+" / "+end+" / "+frames);
                }
                cases++;
            }
            Check(cases==48,"48 dik baskı ve bırakmada basınç süresi üç örnekleme düzeninde korunuyor, yüzey üzerinde kayma oluşmuyor");
        }
        static void TractEdgeChecks(){
            int paths=0;
            foreach(int side in new[]{-1,1})foreach(double angle in new[]{0.0,.8,2.4,3.6})
            foreach(double radial in new[]{.99995,.999995,1.000005})foreach(bool reverse in new[]{false,true}){
                double c=Math.Cos(angle),s=Math.Sin(angle);
                double y=.632+.14*radial*c,z=-.068+.18*radial*s;
                double x=side*(GreyMesh.Data.Profile.At(side,y,z)-.013);
                const double span=.305,seconds=.12;
                Func<double,Point3D> tip=t=>{
                    double along=(reverse?1-t:t)*span-.13;
                    return new Point3D(x,y-.14*s*along,z+.18*c*along);
                };
                // In the narrow loaded interval the depth gain is one. The
                // remaining tract pressure is a quadratic in tangent position.
                double half=Math.Sqrt(Math.Max(0,1-radial*radial));
                double load=seconds*8*half*half*half/(3*span),travel=0;
                if(half>0){
                    const int steps=256;
                    double previous=0;
                    for(int i=0;i<=steps;i++){
                        double along=half*(2.0*i/steps-1);
                        var p=new Point3D(x,y-.14*s*along,z+.18*c*along);
                        double surface=GreyMesh.Data.Profile.At(side,p.Y,p.Z);
                        if(i>0){
                            double step=2*half/steps,mid=along-step*.5,dx=surface-previous;
                            travel+=2*(half*half-mid*mid)*Math.Sqrt(dx*dx+step*step*(.14*.14*s*s+.18*.18*c*c));
                        }
                        previous=surface;
                    }
                }
                foreach(int frames in new[]{1,4,19}){
                    var sensor=new FeatherContact();
                    for(int i=0;i<=frames;i++)sensor.Observe(seconds*i/frames,FeatherContact.At(tip(i/(double)frames),0));
                    var observed=sensor.Take(side<0?0:1);
                    if(Math.Abs(observed.Load-load)>1e-14+.00001*load||Math.Abs(observed.Travel-travel)>1e-14+.002*travel)
                        throw new Exception(String.Format("Omuz kenarındaki temas · {0}/{1}/{2}/{3}, yük {4:E5}/{5:E5}, yol {6:E5}/{7:E5}",
                            side,angle,radial,frames,observed.Load,load,observed.Travel,travel));
                }
                paths++;
            }
            Check(paths==48,"48 kenar geçişinde kısa temasın basıncı ve yüzeydeki yolu üç kare düzeninde korunuyor, dışarıdan geçen gaga temas oluşturmuyor");
        }
        static FeatherContact.Reading ShoulderChord(int side,Point3D a,Point3D b,int steps,double duration){
            var contact=new FeatherContact();
            for(int i=0;i<=steps;i++){
                double u=i/(double)steps;
                contact.Observe(duration*u,FeatherContact.At(a+u*(b-a),0));
            }
            return contact.Take(side<0?0:1);
        }
        static void ShoulderRidges(){
            var skin=GreyMesh.Data.Profile;
            int outer=0,inner=0,tangencies=0;
            foreach(int side in new[]{-1,1})foreach(double z in new[]{-.126,-.097,-.068,-.039,-.010})
            for(int k=161;k<=176;k++){
                // At fixed Z the skin is linear between consecutive grid lines.
                double y=-.54+.007*k,d=.0011;
                double xa=skin.At(side,y-d,z),xc=skin.At(side,y,z),xb=skin.At(side,y+d,z);
                foreach(double limit in new[]{.022,-.045}){
                    var start=new Point3D(side*(skin.At(side,y+d,z)+limit),y+d,z);
                    var end=new Point3D(side*(skin.At(side,y+.0047,z)+limit),y+.0047,z);
                    var tangent=ShoulderChord(side,start,end,1,.1);
                    if(tangent.Load!=0||tangent.Travel!=0||FeatherContact.At(start,0).Pressure!=0||
                        FeatherContact.At(end,0).Pressure!=0)throw new Exception("Teğet yol tüyü yükledi");
                    tangencies++;
                }
                double bend=xc-.5*(xa+xb);
                if(Math.Abs(bend)<1e-6)continue;
                double edge=bend>0?.022:-.045,depth=bend>0?.028:.025;
                if(Math.Min(xa,xb)+edge-.001<.25)continue;
                if(bend>0)outer++;else inner++;
                // The two slopes give a triangular pressure pulse. Its base
                // occupies 60% of the chord, its height follows the depth ramp.
                double offset=edge+.4*bend;
                var a=new Point3D(side*(xa+offset),y-d,z);
                var b=new Point3D(side*(xb+offset),y+d,z);
                double mean=.5*.6*.6*Math.Abs(bend)/depth;
                double length=Math.Sqrt(d*d+(xc-xa)*(xc-xa))+Math.Sqrt(d*d+(xc-xb)*(xc-xb));
                if(FeatherContact.At(a,0).Pressure!=0||FeatherContact.At(b,0).Pressure!=0)
                    throw new Exception("Kısa temasın uçları yüksüz olmalı");
                foreach(int frames in new[]{1,3,14})foreach(bool reverse in new[]{false,true}){
                    var r=ShoulderChord(side,reverse?b:a,reverse?a:b,frames,.1);
                    if(Math.Abs(r.Load-.1*mean)>1e-13||Math.Abs(r.Travel-length*mean)>1e-14)
                        throw new Exception("İki yüksüz örnek arasındaki eğim basınç veya kaymayı değiştirdi");
                }
            }
            Check(outer>0&&inner>0,"Omuz yüzeyinin "+outer+" dış ve "+inner+" iç eğiminde kısa temas iki yönde ve üç örnekleme düzeninde korunuyor");
            Check(tangencies==320,"320 teğet geçişte yuvarlama kaynaklı basınç ve kayma oluşmuyor");
        }
        static void ShoulderArcChecks(){
            var random=new Random(54321);int loaded=0;
            for(int j=0;j<320;j++){
                int side=j%2==0?1:-1;var skin=GreyMesh.Data.Profile;
                Func<Point3D> pick=()=>{
                    double y=.632+(random.NextDouble()-.5)*.24,z=-.068+(random.NextDouble()-.5)*.30;
                    double gap=random.NextDouble()*.106-.063;
                    return new Point3D(side*(skin.At(side,y,z)+gap),y,z);
                };
                var a=pick();var b=pick();var path=b-a;
                var coarse=ShoulderChord(side,a,b,1,.121);
                var fine=ShoulderChord(side,a,b,17,.121);
                // Independent midpoint pressure and surface polyline.
                const int n=16384;
                double previous=skin.At(side,a.Y,a.Z),load=0,travel=0;
                double step=(path.Y*path.Y+path.Z*path.Z)/n/n;
                for(int i=1;i<=n;i++){
                    var end=a+(i/(double)n)*path;
                    double height=skin.At(side,end.Y,end.Z);
                    double pressure=FeatherContact.At(a+((i-.5)/n)*path,0).Pressure;
                    load+=.121*pressure/n;
                    travel+=pressure*Math.Sqrt(step+(height-previous)*(height-previous));previous=height;
                }
                if(load>0)loaded++;
                if(Math.Abs(load-coarse.Load)>2e-6||Math.Abs(travel-coarse.Travel)>2e-6||
                    Math.Abs(coarse.Load-fine.Load)>2e-10||Math.Abs(coarse.Travel-fine.Travel)>2e-9)
                    throw new Exception("Eğik sürtünmenin yükü veya yüzey yolu örnek sayısına bağlı · "+j);
            }
            Check(loaded>0&&loaded<320,"320 eğik geçişte seyrek ve sık hesaplar 16.384 adımlı omuz yüzeyi ölçümüyle uyuşuyor");
        }
        static void ShoulderBoutChecks(){
            int paths=0;
            foreach(int side in new[]{-1,1})foreach(double amount in new[]{.4,1.0,1.25}){
                double y=side<0?.622:.629,dy=.0011;
                var skin=GreyMesh.Data.Profile;
                double bend=skin.At(side,y,-.068)-.5*(skin.At(side,y-dy,-.068)+skin.At(side,y+dy,-.068));
                var a=Shoulder(side,y-dy,.022+amount*bend).Tip;
                var end=Shoulder(side,y+dy,.022+amount*bend).Tip;
                int w=side<0?0:1;
                FeatherPrediction reference=null;
                foreach(int hz in new[]{10,30,120}){
                    var b=Fresh();var f=b.Mind.Feathers;b.Time=100;f.Displacement[w]=f.Afferent[w]=.75;
                    for(int i=0;i<=hz*3;i++){
                        double t=i/(double)hz;
                        f.Contact.Observe(t,FeatherContact.At(a+Life.Unit((t-1.4)*10)*(end-a),0));
                        if(i>0&&i%hz==0){b.Time++;f.Tick(b);}
                    }
                    var p=f.TouchPrediction[w];
                    if(p.Bouts!=(amount<1?1:0)||f.TouchPrediction[1-w].Bouts!=0||!f.Valid()||
                        (amount<1?!(p.HoldWeight>0&&p.SlideWeight>0):p.HoldWeight!=0||p.SlideWeight!=0)||
                        reference!=null&&(Math.Abs(reference.HoldWeight-p.HoldWeight)>1e-17||
                        Math.Abs(reference.SlideWeight-p.SlideWeight)>1e-17))
                        throw new Exception("Kısa omuz temasının kanadı veya öğrenme miktarı kare hızıyla değişti");
                    reference=p;paths++;
                }
            }
            Check(paths==18,"18 duyusal dizide kısa temas yalnız ilgili kanatta bir kez öğreniliyor, teğet ve ıskalama öğrenilmiyor");
        }
        static void CurvedTractChecks(){
            foreach(int side in new[]{-1,1}){
                Func<double,Point3D> surface=t=>{
                    double y=.59+.10*t,z=-.13+.12*t;
                    return new Point3D(side*GreyMesh.Data.Profile.At(side,y,z),y,z);
                };
                const int referenceSteps=1600;
                var previous=surface(0);double length=0;
                for(int i=1;i<=referenceSteps;i++){
                    var point=surface(i/(double)referenceSteps);length+=(point-previous).Length;previous=point;
                }
                double flat=Math.Sqrt(.10*.10+.12*.12);
                if(length<=flat*1.001)throw new Exception("Test yüzeyi ölçülebilir bir eğim içermiyor");
                foreach(int hz in new[]{12,60}){
                    var sensor=new FeatherContact();var depth=new Vector3D(-side*.006,0,0);
                    for(int i=0;i<=hz;i++)sensor.Observe(i/(double)hz,FeatherContact.At(surface(i/(double)hz)+depth,0));
                    var reading=sensor.Take(side<0?0:1);
                    Check(Math.Abs(reading.Load-1)<.01&&Math.Abs(reading.Travel-length)<length*.005&&reading.Travel>flat,
                        "Omuzdaki kayma 3B yüzey uzunluğuna uyuyor · "+side+" / "+hz);
                }
                var press=new FeatherContact();
                for(int i=0;i<=20;i++)press.Observe(i*.045,FeatherContact.At(surface(.5)+new Vector3D(side*(.018-i*.0015),0,0),0));
                var held=press.Take(side<0?0:1);
                Check(held.Load>0&&held.Travel==0,"Aynı tüy bölgesini içeri bastırmak yüzeyde kayma üretmiyor · "+side);
            }
        }
    }
}
