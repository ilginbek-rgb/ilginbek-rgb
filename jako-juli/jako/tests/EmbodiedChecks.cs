using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] StillPath(int hz,int seconds,bool vertical=false){
            var b=Fresh();b.Action=Act.Bakiniyor;b.Time=200;
            var g=new GazeMotion();var neck=new CervicalMotor();var m=new BirdMotion();
            double[] result=new double[seconds*hz+1];
            for(int i=0;i<result.Length;i++){
                double t=200+i/(double)hz;SetAuditoryTime(b,t);m.Sample(b,t,false);
                neck.Body(m,t);g.Update(b,m,t);neck.Head(m,b);
                result[i]=vertical?m.HeadTilt:m.HeadTurn;
            }
            return result;
        }
        static double LagCorrelation(double[] values,int lag){
            double x=0,y=0,xx=0,yy=0,xy=0;int n=values.Length-lag;
            for(int i=0;i<n;i++){
                double a=values[i],b=values[i+lag];x+=a;y+=b;xx+=a*a;yy+=b*b;xy+=a*b;
            }
            return (n*xy-x*y)/Math.Sqrt((n*xx-x*x)*(n*yy-y*y));
        }
        static void PosturalTests(){
            foreach(bool vertical in new[]{false,true}){
                var slow=StillPath(25,120,vertical);var fast=StillPath(100,120,vertical);
                double error=0,step=0,omega=vertical?.9:.65;
                for(int i=1;i<slow.Length;i++){
                    error=Math.Max(error,Math.Abs(slow[i]-fast[i*4]));
                    step=Math.Max(step,Math.Abs(slow[i]-slow[i-1]));
                }
                int holds=0;
                for(int k=12;k<slow.Length;k++){
                    double lo=slow[k],hi=lo;
                    for(int j=k-12;j<k;j++){lo=Math.Min(lo,slow[j]);hi=Math.Max(hi,slow[j]);}
                    if(hi-lo<1)holds++;
                }
                Check(holds>(slow.Length-12)*.30,"Yarım saniyelik pencerelerde başın bir dereceden az oynadığı duruşlar korunuyor · "+vertical);
                int lag=(int)Math.Round(2*Math.PI/omega*25);
                var prior=Enumerable.Range(0,slow.Length).Select(i=>Math.Sin(i*omega/25)).ToArray();
                double corr=LagCorrelation(slow,lag);
                Console.WriteLine("    Hareketsiz tünek · {0} · korelasyon {1:F4} → {2:F4}, hızlar arası fark {3:F3}°, adım {4:F3}°, aralık {5:F2}°",vertical?"eğim":"dönüş",LagCorrelation(prior,lag),corr,error,step,slow.Max()-slow.Min());
                Check(Math.Abs(corr)<.55&&error<1.5&&step<3&&slow.Max()-slow.Min()>3,
                    "İki dakikalık duruş eski periyoda kilitlenmiyor ve kare hızından bağımsız kalıyor · "+vertical);
            }
        }

        static float[] BandTest(int kind){
            var plane=new float[112*112*3];
            for(int y=0;y<112;y++)for(int x=0;x<112;x++){
                float value=(float)(120+70*Math.Sin(.31*(kind==0?x:y)));
                for(int i=0;i<3;i++)plane[i*112*112+112*y+x]=value;
            }
            return VisualEngram.Encode(plane);
        }
        static void RecallChecks(string dir){
            SharedCueChecks(dir);
            PartialRecallChecks();
            RegionalRecallChecks();
            SupportedVisionChecks();
            OverlapRecallChecks();
            PartialLearningChecks(dir);
            TextureLearningChecks();
            DeferredViewChecks();
            var b=Fresh();var memory=b.Attention.Recall;
            var a=new Person{Owner=true};var other=new Person();
            var x=new float[128];var y=new float[128];x[0]=1;y[1]=1;
            a.SetFace(x);other.SetFace(y);b.People.Add(a);b.People.Add(other);
            var p=BandTest(0);var q=BandTest(1);var mask=(float[])p.Clone();
            Array.Clear(mask,64,64);var output=new float[128];
            VisualRecall.Complete(p,mask,0,output);
            Check(output.Take(64).SequenceEqual(mask.Take(64))&&output.Skip(64).Any(v=>Math.Abs(v)>.001)&&
                FaceModel.Similarity(p,output)>FaceModel.Similarity(p,mask)&&
                VisualEngram.Encode(new float[112*112*3])==null,
                "Örtülü bölgedeki yönler tamamlanıyor, görünen hücreler korunuyor ve boş kare iz üretmiyor");
            var id=new PeopleMemory();b.Time=100;
            memory.See(b,a,x,p);Check(memory.Activity==null&&a.Engram.Encounters==0,"Yüz izni yokken bellek üretilemiyor");
            memory.Enabled=true;
            for(int i=0;i<120;i++){SetAuditoryTime(b,100+i*.75);id.Frame(b,x,.75,p);}
            Check(a.Engram.Encounters==1&&other.Engram.Encounters==0&&id.Current==a,
                "Kesintisiz 120 yüz örneği yalnız bir öğrenme karşılaşması");
            id.NoFace();b.Time=205;b.Fraction=0;
            Check(memory.Strength(205)>0&&memory.Strength(220)<memory.Strength(205)&&!b.PersonSeen&&
                b.VisiblePerson==null&&id.Current==null,"Görünmeyen kişinin etkinliği sönüyor ve sahte canlı yüz oluşturmuyor");
            memory.See(b,other,y,q);
            var m=b.Mind.Language;var word=Symbol('k');b.Time=240;
            m.Learn(b,new[]{word},new double[LanguageMemory.Dimensions],240,"a",a);
            var voice=m.Lookup(word.Key).Voice;
            b.Time=246;memory.Clear();memory.Cue(b,246,246,voice.Number);
            Check(memory.Activity==null,"Tek birliktelik sesle görsel geri çağırmaya yetmiyor");
            b.Time=300;m.Learn(b,new[]{word},new double[LanguageMemory.Dimensions],300,"b",a);
            int seed=b.Seed;var action=b.Action;int visits=a.Visits;
            b.Time=330;var scene=b.Attention.Language;
            var episode=scene.Begin(b,"ses",soundEnd:330);scene.Recognized(b,episode,new System.Collections.Generic.List<HeardWord>{word});
            Check(memory.Anticipation(330)>.12&&FaceModel.Similarity(memory.Activity,p)>.1&&
                b.VisiblePerson==null&&!b.PersonSeen&&b.Seed==seed&&b.Action==action&&a.Visits==visits,
                "Daha sonra tek başına duyulan sözcük görsel örüntüyü canlandırıyor, kişi, karar ve ziyaret değişmiyor");
            var ca=a.SoundLinks.Single();double prior=ca.Strength;
            for(int i=0;i<3;i++){b.Time++;id.Frame(b,y,.8,q,331+i);}
            Check(id.Current==other&&a.Engram.Tests==1&&a.Engram.Error>.99&&a.Vector.SequenceEqual(x)&&
                ca.Probes==1&&ca.Strength==prior,"A’nın sesi ile B’nin gerçek yüzü çelişince hata yükseliyor, tanıma ve kayıtlı şablon korunuyor");
            b.Time=360;memory.Clear();memory.Cue(b,360,360,voice.Number);
            b.Time++;memory.See(b,a,x,p,361);
            Check(a.Engram.Tests==2&&Near(a.Engram.Error,.5)&&a.Engram.Encounters==2,
                "Doğru eşleşme, yeni örnek öğrenilmeden önce sınanıyor");
            b.Time=390;SocialLearning.Hear(b,other,voice,390);
            b.Time=430;SocialLearning.Hear(b,other,voice,430);
            b.Time=440;memory.Clear();memory.Cue(b,440,440,voice.Number);
            Check(memory.Activity==null,"İki kişide ortak ses belirsiz kalıyor");
            var original=other.Engram.Pattern;other.Engram.Pattern=null;
            memory.Cue(b,440,440,voice.Number);
            Check(memory.Activity==null,"Henüz görsel örüntüsü olmayan tanıdık da ortak sesin karışmasını önlüyor");
            other.Engram.Pattern=original;
            b.Time=451;memory.See(b,a,x,q);
            var learned=a.Engram.Pattern;
            Check(FaceModel.Similarity(learned,q)>FaceModel.Similarity(p,q)&&a.Vector.SequenceEqual(x),
                "Yeni görünümle yön örüntüsü uyarlanıyor, kimlik çıpası sabit kalıyor");
            var store=new Store(dir);store.Save(b);var copy=Store.Read(store.FileName);
            var saved=copy.People[0];
            Check(!copy.Attention.Recall.Enabled&&copy.Attention.Recall.Activity==null&&saved.Engram.Pattern==null&&saved.Vector==null&&
                !File.ReadAllText(store.FileName).Contains("<Pattern>"),"Dosya açıldığında görüntü etkinliği ve düz metin yüz özellikleri bulunmuyor");
            saved.Unlock();
            Check(saved.Engram.Pattern.SequenceEqual(learned)&&saved.SoundLinks.Single().Pairings==2&&saved.Engram.Tests==2,
                "Yön bağlantıları şifreli saklanıyor, sonradan izinle aynı örüntü açılıyor");
            var xml=XDocument.Load(store.FileName);
            foreach(string tag in new[]{"Engram","Contact","Pairings","PredictionError","Probes"})
                foreach(var n in xml.Descendants(tag).ToList())n.Remove();
            string legacy=Path.Combine(dir,"eski.xml");xml.Save(legacy);
            var old=Store.Read(legacy);old.People[0].Unlock();
            Check(old.People[0].Vector.SequenceEqual(x)&&old.People[0].Engram.Pattern==null&&
                old.People[0].SoundLinks[0].Pairings==0,"Eski profilde hayali görüntü ve geriye dönük deneyim yok");
            Life.AdvanceAway(b,5);Check(memory.Activity==null&&memory.Strength(b.Time)==0,"Çevrimdışı aralık geçici etkinliği siliyor");
        }
        static void ContactSequence(Bird b,Person person,int hz,double speed,double change,bool broken=false,bool miss=false){
            var s=b.Attention;s.Clear();b.Stress=.4;b.VisiblePerson=person;b.PersonSeen=person!=null;
            double start=b.Time+10;double pupil=0;var eye=new GazeMotion();var m=new BirdMotion();
            for(int i=0;i<=hz*5;i++){
                double t=i/(double)hz;SetAuditoryTime(b,start+t);
                bool stroke=t>1&&t<=2;
                if(t>=2.5)b.Stress=.4+change;
                var at=new Point(Math.Min(1,Math.Max(0,t-1))*speed*100,0);
                s.Touch.Sample(at,100,miss?.3:0,stroke&&!miss?ContactSite.Head:ContactSite.None,b.ObservationTime);
                s.ObserveSenses(b,!broken||t<1.5||t>1.95,false,true);
                m.Sample(b,b.ObservationTime,false);eye.Update(b,m,b.ObservationTime);
                if(t>1.25&&t<2)pupil=Math.Max(pupil,m.Pupil);
                if(s.BodySense.Activation(b.ObservationTime)>1||Math.Abs(s.BodySense.Tone(b.ObservationTime))>1)
                    throw new Exception("Duyusal kazanç sınırı");
            }
            if(!(pupil>0))throw new Exception("Göz sinyali");
        }
        static void BodilyChecks(string dir){
            ContactSpeedChecks(Path.Combine(dir,"hiz"));
            SomaticTimingChecks();
            var b=Fresh();b.Action=Act.Bakiniyor;int seed=b.Seed;
            var a=new Person();var v=new Person();b.People.Add(a);b.People.Add(v);
            for(int i=0;i<12;i++){
                ContactSequence(b,a,20,.18,-.03);ContactSequence(b,v,80,.18,.03);ContactSequence(b,a,40,2.8,.03);
            }
            double slow=a.Contact.Expected(1,.075),fast=a.Contact.Expected(1,1),other=v.Contact.Expected(1,.075);
            Console.WriteLine("    Temas · aynı kişi yavaş {0:F3}, hızlı {1:F3}, diğer kişi yavaş {2:F3}",slow,fast,other);
            Check(slow>.35&&fast<-.35&&other<-.35&&a.Contact.Episodes[1]==24&&v.Contact.Episodes[1]==12&&
                a.Contact.Episodes[0]==0,"Temas sonucunu kişi ve hız ayırıyor, anatomik bölgeler karışmıyor");
            var before=a.Contact.Episodes[1];
            ContactSequence(b,a,20,.18,-.12,true);ContactSequence(b,a,20,.18,-.12,false,true);
            Check(a.Contact.Episodes[1]==before&&b.Action==Act.Bakiniyor&&b.Seed==seed&&b.VocalMotif==0,
                "Kesilen temas ve yalnızca yaklaşma öğrenilmiyor, ses ya da eylem tetiklenmiyor");
            var one=Fresh();var two=Fresh();
            ContactSequence(one,null,20,.42,.04);ContactSequence(two,null,80,.42,.04);
            Check(one.Mind.Senses.Contact.Episodes[1]==1&&two.Mind.Senses.Contact.Episodes[1]==1&&
                Near(one.Mind.Senses.Contact.Expected(1,.2),two.Mind.Senses.Contact.Expected(1,.2)),
                "Aynı okşama 20 ve 80 Hz’de tek ve eşit duyu deneyimi oluşturuyor");
            var quiet=Fresh();ContactSequence(quiet,null,40,.18,0);
            Check(quiet.Mind.Senses.Contact.Weights.All(w=>w==0),"İlk uyarılmanın sönmesi tek başına olumlu değer öğretmiyor");
            var store=new Store(dir);store.Save(b);var copy=Store.Read(store.FileName);
            Check(copy.People[0].Contact.Weights.SequenceEqual(a.Contact.Weights)&&
                copy.Mind.Senses.Contact.Episodes.SequenceEqual(b.Mind.Senses.Contact.Episodes),"Kişiye özgü dokunma ağırlıkları kayıt dönüşünde korunuyor");
        }
        static void EmbodiedChecks(string dir){
            PosturalTests();RecallChecks(Path.Combine(dir,"imge"));BodilyChecks(Path.Combine(dir,"dokunus"));
        }
    }
}
