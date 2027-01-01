using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void ReceptiveChecks(string dir)
        {
            SoloVisionChecks(Path.Combine(dir,"solo"));
            LocalContextChecks(Path.Combine(dir,"nearby"));
            CameraCoverageChecks(dir);
            SightForecastChecks(dir);
            CameraGainChecks(dir);
            LateContextChecks();
            CameraDeadlineChecks();
            OpeningFrameChecks();
            MixedWindowChecks(dir);
            CompanyChecks(dir);
            ReceptiveTrendChecks(dir);
            var b=Fresh();var m=b.Mind.Language;var pool=m.ReceptivePool;
            var x=Symbol('x');var y=Symbol('y');var z=Symbol('z');
            int seed=b.Seed;var before=b.Action;var intention=b.Mind.Intention;
            var cues=new double[LanguageMemory.Dimensions];const int objectId=46;
            const int both=ReceptiveMemory.Screen|ReceptiveMemory.Camera;
            for(int i=0;i<40;i++){
                At(b,100+20*i);cues[4]=.75;cues[objectId]=i%2==0?.86:0;
                var token=i%2==0?x:y;
                m.Learn(b,new[]{token,token,z},cues,b.Time,"a",null,null,null,both);
                m.Learn(b,new[]{token,z},cues,b.Time+1,"a",null,null,null,both);
            }
            var unit=m.Lookup(x.Key).Receptive;
            var link=unit.Links.Single(v=>v.Cue==objectId);
            var constant=unit.Links.Single(v=>v.Cue==4);
            var filler=m.Lookup(z.Key).Receptive;
            Check(pool.Windows.All(v=>v==40)&&unit.Trials.All(v=>v==20)&&link.Hits==20&&link.Probes==19,
                "Aynı bölümdeki tekrarlar ve bir saniye sonraki kopya alıcı sinapsa ikinci kez yazılmıyor");
            Check(constant.Weight(pool,unit)==0&&constant.Advantage==0&&link.Weight(pool,unit)>.6&&link.Advantage>.15,
                "Her konuşmada görülen kuştan farklı olarak ayırt edici nesne sonraki gözlemin tahminini iyileştiriyor");
            Check(filler.Links.Single(v=>v.Cue==objectId).Weight(pool,filler)==0,
                "Karşılaştırma örneği olmayan dolgu sözcüğünün tek başına ayırt edici gücü yok");
            double initial=link.Weight(pool,unit);At(b,900);
            m.Learn(b,new[]{x},new double[cues.Length],900,"b",null);
            Check(unit.Trials[0]==21&&unit.Trials[1]==20&&unit.Trials[2]==20&&Near(link.Weight(pool,unit),initial),
                "Kapalı ekran ve eksik kamera örneği olumsuz görsel kanıt sayılmıyor");
            At(b,903);m.Learn(b,new[]{x,y},cues,903,"b",null,null,null,both);
            Check(pool.Windows[0]==42&&unit.Windows(pool,0)==41&&m.Lookup(y.Key).Voice.Heard==21&&
                m.Lookup(y.Key).Receptive.Trials[2]==21&&unit.Trials[2]==20&&Near(link.Weight(pool,unit),initial),
                "Kısmen bastırılan bir bölümde yeni sözcük korunuyor, yanlış yokluk örneği yazılmıyor");
            Check(seed==b.Seed&&b.Action==before&&b.Mind.Intention==intention&&b.VocalMotif==0,
                "Alıcı devre rastgele sayı, seçilen hareket, niyet ve ses durumu tüketmiyor");
            var store=new Store(dir);store.Save(b);
            var copy=Store.Read(store.FileName);var cm=copy.Mind.Language;
            var restored=cm.Lookup(x.Key).Receptive.Links.Single(v=>v.Cue==objectId);
            Check(restored.Hits==link.Hits&&restored.Advantage==link.Advantage&&restored.Probes==link.Probes&&
                Near(restored.Weight(cm.ReceptivePool,cm.Lookup(x.Key).Receptive),initial),"Tahmin hatası ve rakip gözlemler kayıtta korunuyor");
            var doc=XDocument.Load(store.FileName);doc.Descendants("Receptive").Remove();doc.Descendants("ReceptivePool").Remove();
            string path=Path.Combine(dir,"eski.xml");doc.Save(path);var legacy=Store.Read(path);
            Check(legacy.Mind.Language.Entries.All(w=>w.Receptive.Trials.Sum()==0)&&legacy.Mind.Language.ReceptivePool.Windows.Sum()==0,
                "Eski ağırlıklardan yapay karşılaşma veya geriye dönük doğrulama üretilmiyor");
            bool same=true;
            for(int i=0;i<128;i++){
                copy.Seed=legacy.Seed=1000003*(i+1);
                var a=cm.Choose(copy,i%2==0,i%3==0);
                var c=legacy.Mind.Language.Choose(legacy,i%2==0,i%3==0);
                same&=(a==null?0:a.Number)==(c==null?0:c.Number)&&copy.Seed==legacy.Seed&&
                    cm.Ready(copy)==legacy.Mind.Language.Ready(legacy)&&Near(cm.Opportunity(copy),legacy.Mind.Language.Opportunity(legacy));
            }
            Check(same,"128 aynı başlangıçta dolu ve boş alıcı ağla konuşma hazırlığı, fırsatı, seçimi ve rastgele dizi aynı");
            for(int i=0;i<24;i++){
                At(b,1000+20*i);cues[objectId]=i%2==0?0:1;
                m.Learn(b,new[]{i%2==0?x:y},cues,b.Time,"b",null,null,null,both);
            }
            Check(link.Weight(pool,unit)<initial*.4&&link.Advantage<0,
                "Çelişen örnekler biriken bağı zayıflatıyor ve eski tahminin hatasını açığa çıkarıyor");
            restored.Advantage=Double.NaN;Check(!cm.Valid(copy.Time),"Geçersiz alıcı hata değeri reddediliyor");
            restored.Advantage=0;restored.Hits=21;Check(!cm.Valid(copy.Time),"Gözlem sayısını aşan eşleşme reddediliyor");
            var fresh=Fresh();At(fresh,120);CameraView(fresh,new RoomItem[0]);var scenes=fresh.Attention.Language;
            var episode=scenes.Begin(fresh,"c",false,true);
            At(fresh,124);var next=scenes.Begin(fresh,"c");
            Check(episode.Sensors==both&&next.Sensors==0,"Duyum anındaki cihaz bilgisi geç çözümde sonraki görüntüyle karışmıyor");
        }
    }
}
