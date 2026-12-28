using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using D=System.Drawing;

namespace Tunek
{
    public static partial class Checks
    {
        static RoomItem Stimulus(int kind,int tone,int ratio){
            using(var map=new D.Bitmap(100,100)){
                using(var g=D.Graphics.FromImage(map))g.Clear(tone==0?D.Color.Red:tone==1?D.Color.Blue:D.Color.Green);
                var r=new D.Rectangle(10,10,ratio<0?36:72,ratio>0?36:72);
                return new RoomItem{Class=kind,Attributes=Appearance.Measure(map,r)};
            }
        }
        static HeardWord Symbol(char key){
            return new HeardWord{Key=new string(key,24),Confidence=.91,Features=new byte[108],Envelope=new byte[0]};
        }
        static Bird AttributeStudy(int condition,bool repeated){
            var b=Fresh();var scene=b.Attention.Language;
            for(int i=0;i<32;i++){
                int category=i%2,other=(i/2)%3;
                int tone=condition==1?other:category;
                int ratio=condition==0?other-1:category==0?-1:1;
                if(condition==4)ratio=i%4<2?-1:1;
                int kind=condition==3?37:30+(i/6)%3;
                var input=new[]{Stimulus(kind,tone,ratio)};
                double t=100+i*35;
                At(b,t);CameraView(b,input);At(b,t+1.25);CameraView(b,input);
                var label=Symbol(category==0?'x':'y');
                var sample=scene.Begin(b,"deney");
                var tokens=new List<HeardWord>{label,Symbol('z'),label};
                if(condition==4)tokens.Add(Symbol(ratio<0?'p':'q'));
                scene.Recognized(b,sample,tokens);
                if(repeated)for(int k=1;k<=10;k++){At(b,t+1.25+k*.1);CameraView(b,input);}
                At(b,t+9);scene.Tick(b);CameraView(b,new RoomItem[0]);
            }
            return b;
        }
        static double OnNewItem(Bird b,char key,int hue,int ratio){
            var memory=b.Mind.Language;var entry=memory.Entries.Single(w=>w.Key[0]==key);
            var scene=b.Attention.Language;var item=new[]{Stimulus(55,hue,ratio)};double t=b.ObservationTime+35;
            At(b,t);CameraView(b,item);At(b,t+1.25);CameraView(b,item);
            double value=entry.Use(b,scene.SpeakingContext(b),memory);
            At(b,t+2);CameraView(b,new RoomItem[0]);
            return value;
        }
        static void ConceptChecks(string dir){
            VisualConjunctionChecks(dir);
            UnseenAttributeControls();
            AttributeCarrierChecks();
            var hue=AttributeStudy(0,false);var ratio=AttributeStudy(1,false);
            double a=OnNewItem(hue,'x',0,1),b=OnNewItem(hue,'x',1,1);
            double c=OnNewItem(ratio,'x',2,-1),d=OnNewItem(ratio,'x',2,1);
            Console.WriteLine("    Yeni nesnede renk {0:F3}/{1:F3}, oran {2:F3}/{3:F3}",a,b,c,d);
            Check(a>.25&&b==0&&c>.25&&d==0,"Daha önce görülmeyen nesnede ortak renk ve en-boy oranı ayrı ayrı aktarılıyor");
            Check(OnNewItem(hue,'z',0,1)<.03&&OnNewItem(AttributeStudy(2,false),'x',0,-1)==0&&
                OnNewItem(AttributeStudy(3,false),'x',0,-1)==0,"Dolgu sözcüğü, ayrışmayan iki özellik ve tek nesne sınıfı yeni örneğe kesin anlam taşımıyor");
            var dense=AttributeStudy(0,true);
            var memory=hue.Mind.Language;
            Check(dense.Mind.Language.Entries[0].Attributes.Strength.SequenceEqual(memory.Entries[0].Attributes.Strength)&&
                dense.Mind.Language.VisualBackground.Mass==memory.VisualBackground.Mass,
                "Aynı konuşmada sözcük ve kamera karesi tekrarları örnek ağırlığını çoğaltmıyor");
            var test=Fresh();var scenes=test.Attention.Language;
            var pair=new[]{Stimulus(23,0,1),Stimulus(24,1,-1)};
            At(test,100);CameraView(test,pair);At(test,101.25);CameraView(test,pair);
            Check(scenes.Begin(test,"test").Example==null,"İki yeni nesne birlikte göründüğünde keyfî etiket atanmıyor");
            scenes.Clear();At(test,112);CameraView(test,new[]{pair[0]});
            Check(scenes.Begin(test,"test").Example==null,"Tek bir kamera karesi kavramsal bağ üretmiyor");
            BindingChecks();
            VisualConceptChecks(System.IO.Path.Combine(dir,"gorsel-kavram"));
            var store=new Store(dir);store.Save(hue);var copy=Store.Read(store.FileName);
            // Compare retrieval at the same age. Each probe advances the clock by 37 seconds.
            double original=OnNewItem(hue,'x',0,1);
            Check(original>.25&&Near(OnNewItem(copy,'x',0,1),original)&&copy.Mind.Language.Valid(copy.ObservationTime),
                "Genelleme görüntü saklamadan kayıttan dönüyor");
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("Attributes").Remove();xml.Descendants("VisualBackground").Remove();xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName);
            Check(legacy.Mind.Language.Entries.Count==memory.Entries.Count&&OnNewItem(legacy,'x',0,1)==0,
                "Eski sözcüklere geriye dönük renk veya oran yakıştırılmıyor");
            copy.Mind.Language.Entries[0].Attributes.Strength[0]=Double.NaN;
            Check(!copy.Mind.Language.Valid(copy.ObservationTime),"Bozuk özellik bağlantısı geçerli kayıt sayılmıyor");
            ExclusionChecks();
        }
        static void UnseenAttributeControls(){
            var serializer=new System.Xml.Serialization.XmlSerializer(typeof(AttributeLinks));
            foreach(bool hue in new[]{true,false}){
                int channel=hue?0:Appearance.Hues;
                Func<int,int,VisualExample> sample=(kind,value)=>{
                    var a=new double[Appearance.Width];a[hue?Appearance.Hues:0]=1;
                    if(value>=0)a[channel+value]=1;
                    return new VisualExample{Kind=kind,Activity=a};
                };
                var word=new AttributeLinks();var partial=new AttributeLinks();var completed=new AttributeLinks();
                for(int i=0;i<32;i++){
                    var positive=sample(20+i%3,0);
                    word.Observe(positive);partial.Observe(positive);completed.Observe(positive);
                    partial.Observe(sample(40+i%3,-1));completed.Observe(sample(40+i%3,0));
                }
                int chosen;
                Check(word.Tuning(partial,out chosen)<1e-8&&word.Tuning(completed,out chosen)<1e-8&&partial.Valid(),
                    "Özellik yalnız sözcükle birlikte görülebiliyorsa görünmeyen karşılaştırmalar yalancı bağ üretmiyor · "+channel);
                var text=new System.IO.StringWriter();serializer.Serialize(text,partial);
                var resumed=(AttributeLinks)serializer.Deserialize(new System.IO.StringReader(text.ToString()));
                var savedStrength=(double[])resumed.Strength.Clone();
                for(int i=0;i<20;i++){
                    var positive=sample(20+i%3,0);var different=sample(40+i%3,1);
                    foreach(var bg in new[]{partial,resumed,completed}){bg.Observe(positive);bg.Observe(different);}
                    word.Observe(positive);
                }
                double gain=word.Tuning(partial,out chosen);
                Check(gain>.25&&chosen==channel&&Near(gain,word.Tuning(completed,out chosen))&&
                    Near(gain,word.Tuning(resumed,out chosen))&&resumed.Valid(),
                    "Okunabilir karşı örneklerle aynı bağ güçleniyor ve kayıttan dönen belirsizlik korunuyor · "+channel);
                var old=XDocument.Parse(text.ToString());old.Root.Element(hue?"UnknownHue":"UnknownAspect").Remove();
                var legacy=(AttributeLinks)serializer.Deserialize(old.CreateReader());
                Check(legacy.Valid()&&legacy.UnknownHue==0&&legacy.UnknownAspect==0&&legacy.Strength.SequenceEqual(savedStrength),
                    "Eski kayda geçmişte eksik olabilecek bir ölçüm eklenmiyor · "+channel);
                if(hue)resumed.UnknownHue=resumed.Mass;else resumed.UnknownAspect=double.NaN;
                Check(!resumed.Valid(),"Gözlem toplamıyla çelişen eksik özellik kaydı reddediliyor · "+channel);
            }
        }
        static void AttributeCarrierChecks(){
            var serializer=new System.Xml.Serialization.XmlSerializer(typeof(AttributeLinks));
            foreach(bool hue in new[]{true,false})foreach(bool missing in new[]{true,false}){
                int channel=hue?0:Appearance.Hues;
                Func<int,int,VisualExample> sample=(kind,value)=>{
                    var values=new double[Appearance.Width];values[hue?Appearance.Hues:0]=1;
                    if(value>=0)values[channel+value]=1;
                    return new VisualExample{Kind=kind,Activity=values};
                };
                var word=new AttributeLinks();var bg=new AttributeLinks();int chosen;
                for(int i=0;i<36;i++){
                    var seen=i%3==2?sample(21+i%2,missing?-1:1):sample(20,0);
                    word.Observe(seen);bg.Observe(seen,false);
                    for(int j=0;j<4;j++)bg.Observe(sample(40+j,1),false);
                }
                var saved=new System.IO.StringWriter();serializer.Serialize(saved,word);
                var copy=(AttributeLinks)serializer.Deserialize(new System.IO.StringReader(saved.ToString()));
                var legacy=XDocument.Parse(saved.ToString());legacy.Root.Element("Carriers").Remove();
                var older=(AttributeLinks)serializer.Deserialize(legacy.CreateReader());
                if(older.Tuning(bg,out chosen)<=.08||word.Tuning(bg,out chosen)!=0||copy.Tuning(bg,out chosen)!=0)
                    throw new Exception("Tek görünür taşıyıcı genel özellik sanıldı · "+channel+" / "+missing);
                var initial=older.Tuning(bg,out chosen);
                var first=sample(20,0);older.Observe(first);
                if(older.Carriers.Located[channel]!=1||initial<=0||!older.Valid())throw new Exception("Geçmişe taşıyıcı atandı");
                for(int i=0;i<32;i++){
                    var seen=sample(20+i%3,0);
                    word.Observe(seen);copy.Observe(seen);bg.Observe(seen,false);
                    for(int j=0;j<4;j++)bg.Observe(sample(40+j,1),false);
                }
                double gain=word.Tuning(bg,out chosen);
                Check(gain>.25&&chosen==channel&&Near(gain,copy.Tuning(bg,out chosen))&&word.Valid()&&copy.Valid()&&bg.Carriers==null,
                    "Özellik ayrı sınıflarda gerçekten görülünce sözcük bağı aktarılabiliyor · "+channel+" / "+missing);
                copy.Carriers.Balance[channel]=copy.Carriers.Located[channel]+1;
                if(copy.Valid())throw new Exception("Oylardan daha büyük tek sınıf ağırlığı kabul edildi");
            }
        }
        static void BindingChecks(){
            LegacyRivalChecks();
            var b=AttributeStudy(4,false);var view=b.Attention.Language;
            var items=new[]{Stimulus(55,0,-1),Stimulus(56,0,1),Stimulus(57,1,-1)};
            At(b,1500);CameraView(b,items);At(b,1501.25);CameraView(b,items);
            var seed=b.Seed;var action=b.Action;var intent=b.Mind.Intention;
            var memory=b.Mind.Language;
            double evidence=memory.VisualBackground.Mass;
            foreach(char key in new[]{'x','p'}){
                var turn=view.Begin(b,"karışık");
                view.Recognized(b,turn,new List<HeardWord>{Symbol(key),Symbol(key)});
                Check(view.BoundKind(b.ObservationTime)<0,"Tek ipucu iki nesneyle uyuşuyorsa tekrar belirsizliği gidermiyor · "+key);
            }
            var pair=new List<HeardWord>{Symbol('p'),Symbol('x')};
            view.Recognized(b,view.Begin(b,"karışık"),pair);
            Check(view.BoundKind(b.ObservationTime)==55&&b.Seed==seed&&b.Action==action&&b.Mind.Intention==intent&&
                view.AttributeFit(b,memory.Entries.Single(w=>w.Key[0]=='y'),memory)==0,
                "İki ayrı belirsiz ipucu bir nesnede birleşiyor, motor ve eylem seçimi değişmiyor");
            view.Recognized(b,view.Begin(b,"çelişki"),new List<HeardWord>{Symbol('y'),Symbol('q')});
            Check(view.BoundKind(b.ObservationTime)<0,"Ayrı nesnelerin özellikleri birleştirilerek hayali bir nesne üretilmiyor");
            var pending=view.Begin(b,"geç");At(b,1502.5);CameraView(b,items.Take(2).ToArray());
            view.Recognized(b,pending,pair);
            Check(view.BoundKind(b.ObservationTime)<0,"Konuşma çözülürken rakip görüntüden çıkarsa aday kendiliğinden doğrulanmıyor");
            At(b,1511);view.Tick(b);
            Check(memory.VisualBackground.Mass==evidence,"Çıkarımla edinilen bağ yeni kamera kanıtı olarak öğrenilmiyor");
        }
        static void LegacyRivalChecks(){
            int examined=0;
            foreach(bool colour in new[]{true,false}){
                var b=AttributeStudy(colour?0:1,false);
                var word=Learned(b,'x');
                word.Attributes.Concepts=new VisualLinks();
                var strength=(double[])word.Attributes.Strength.Clone();
                var movement=b.Action;var seed=b.Seed;
                foreach(bool reversed in new[]{false,true})
                foreach(bool measurable in new[]{true,false}){
                    var target=Stimulus(55,0,-1);
                    var rival=Stimulus(56,1,1);
                    if(!measurable){
                        if(colour)Array.Clear(rival.Attributes,0,Appearance.Hues);
                        else Array.Clear(rival.Attributes,Appearance.Hues,3);
                    }
                    var scene=reversed?new[]{rival,target}:new[]{target,rival};
                    PresentField(b,scene,b.ObservationTime+35);
                    var view=b.Attention.Language;var episode=view.Begin(b,"iki nesne");
                    view.Recognized(b,episode,new List<HeardWord>{Symbol('x')});
                    if(view.BoundKind(b.ObservationTime)!=(measurable?55:-1))
                        throw new Exception("Eski ipucunda görünmeyen özelliğe göre eleme");
                    view.Discard(episode);
                    At(b,b.ObservationTime+2);CameraView(b,new RoomItem[0]);examined++;
                }
                if(!strength.SequenceEqual(word.Attributes.Strength)||b.Seed!=seed||b.Action!=movement)
                    throw new Exception("Alıcı karşılaştırma eski ağırlığı veya hareketi değiştirdi");
            }
            Check(examined==8,"Eski renk ve oran bağları yeni iki nesnede okunabilir rakip gerektirir, sıra sonucu etkilemez");
        }
        static void ExclusionChecks(){
            var c=new SensoryCircuit();
            for(int i=0;i<64;i++)CueTrial(c,-1,i%2==0?SoundCue:HeadCue,20,i%2==0?2:4);
            var unchanged=SensoryWeights(c);var t=new SensoryTrace();
            for(int i=0;i<=37;i++)t.Sample(c,i*.05,i==4?1<<NearCue:0,1);
            double prior=t.Prediction(HeadCue,1.85);
            for(int i=38;i<=54;i++)t.Sample(c,i*.05,0,1);
            double after=t.Prediction(HeadCue,2.7);
            Console.WriteLine("    Erken ses gelmeyince geç duyum beklentisi {0:F3} → {1:F3}",prior,after);
            Check(prior>.35&&prior<.65&&after>.90&&after<1&&t.Prediction(BeakCue,2.7)==0&&unchanged.SequenceEqual(SensoryWeights(c)),
                "Tam gözlenen sessizlikte yalnızca destekli alternatif güçleniyor, çıkarım deneyim olarak kaydedilmiyor");
            t.OwnVoice(2.75);
            Check(t.Prediction(HeadCue,2.75)==0&&t.Surprise(2.75)==0,"Kendi sesi işitmeyi maskelediğinde sessizlikten sonuç çıkarılmıyor");
            t=new SensoryTrace();
            for(int i=0;i<=20;i++)t.Sample(c,i*.05,i==4?1<<NearCue:0,1);
            t.Sample(c,2.7,0,1);
            Check(t.Prediction(HeadCue,2.7)==0&&t.Surprise(2.7)==0&&unchanged.SequenceEqual(SensoryWeights(c)),
                "Ölçüm kaybı erken olasılığı elemiyor ve geç olasılığa sahte kanıt eklemiyor");
            var open=new SensoryCircuit();
            for(int i=0;i<60;i++)CueTrial(open,-1,i%3==0?SoundCue:i%3==1?HeadCue:-1,20,i%3==0?2:i%3==1?4:6.5);
            t=new SensoryTrace();
            for(int i=0;i<=54;i++)t.Sample(open,i*.05,i==4?1<<NearCue:0,1);
            Check(t.Prediction(HeadCue,2.7)>.2&&t.Prediction(HeadCue,2.7)<.65,
                "Hiçbir olayın gelmemesi de olasıysa geri kalan seçenek kesinleşmiyor");
        }
    }
}
