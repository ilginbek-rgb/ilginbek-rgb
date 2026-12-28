using System;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double FeatherEncounter(FeatherPrediction p,double load,double slip,double outcome,int intervals=1){
            var quiet=new FeatherContact.Reading();
            p.Observe(true,quiet,.4,.4,.4,1);
            double result=.4*(1-outcome);long count=p.Bouts;
            var input=new FeatherContact.Reading{Load=load/intervals,Travel=slip/intervals};
            for(int i=0;i<intervals;i++)
                p.Observe(true,input,.4,.4,i+1==intervals?result:.4,1);
            var expected=p.ExpectedChange;
            if(!expected.HasValue||p.Bouts!=count||Math.Abs(expected.Value)>1)
                throw new Exception("Tüy beklentisi yük altındayken sonuçla karıştı");
            p.Observe(true,quiet,.4,result,result,1);
            if(!p.Valid()||p.ExpectedChange.HasValue||p.Bouts!=count+1||!Near(p.LastError,outcome-expected.Value))
                throw new Exception("Tüy sonucunun sayısı veya tahmin hatası hatalı");
            return expected.Value;
        }
        static void FeatherResponseChecks(string dir){
            var bird=Fresh();var pair=bird.Mind.Feathers.TouchPrediction;
            var seed=bird.Seed;var purpose=bird.Mind.Intention;var action=bird.Action;
            var p=pair[0];var inverse=pair[1];
            for(int i=0;i<90;i++){
                double load=.7+.11*(i%3);
                double slip=new[]{.0,.03,.075,.16,.3,.43,.0,.22}[i%8];
                double change=.64*(1-Math.Exp(-slip/.26));
                double a=FeatherEncounter(p,load,slip,change);
                double b=FeatherEncounter(inverse,load,slip,-change,4);
                if(!Near(a,-b))throw new Exception("Omuz veya örnek sayısı tahmini yönlendirdi");
            }
            Check(p.Bouts==90&&inverse.Bouts==90&&Near(p.Response.Mass,inverse.Response.Mass)&&
                Near(p.Response.Confidence.Evidence,inverse.Response.Confidence.Evidence),
                "İki omuz aynı temaslarla zıt sonuçlar öğreniyor, dört aralığa bölmek yeni kanıt oluşturmuyor");
            double original=0,revised=0;
            foreach(double slip in new[]{.0,.08,.28,.4}){
                double outcome=.64*(1-Math.Exp(-slip/.26));
                double prior=(1-Math.Exp(-.79))*p.HoldWeight+(1-Math.Exp(-slip/.05))*p.SlideWeight;
                original+=Math.Abs(outcome-prior);
                revised+=Math.Abs(outcome-FeatherEncounter(p,.79,slip,outcome));
            }
            Check(original>.2&&revised<original*.3&&inverse.Bouts==90&&
                bird.Seed==seed&&bird.Mind.Intention==purpose&&bird.Action==action,
                "Aynı basınçla yeni kayma uzunlukları ve durağan temas ayrılıyor, karşı omuz ve kararlar korunuyor");
            var quiet=new FeatherContact.Reading();
            var touch=new FeatherContact.Reading{Load=.79,Travel=.28};
            double weight=p.Response.Mass,checks=p.Response.Confidence.Evidence;
            p.Observe(true,touch,.6,.6,.58,.15);
            p.Observe(true,quiet,.6,.58,.6,.15);
            Check(p.Response.Mass==weight&&p.Response.Confidence.Evidence==checks&&Near(p.LastError,0),
                "Sonraki sessiz aralıkta kaybolan tek parıltı sıfır etki öğretemiyor");

            var store=new Store(dir);store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Feathers.TouchPrediction[0];
            double surprise=FeatherEncounter(p,.79,.28,-.45);
            double familiar=FeatherEncounter(copy,.79,.28,.42);
            Check(Near(surprise,familiar)&&surprise>.35&&copy.Valid(),
                "İlk sessiz ölçümün sonucu son yük altında sabitlenmiş tahmine sızmıyor, kayıt aynı beklentiyi üretiyor");
            double once=p.Response.Mass;
            double second=FeatherEncounter(p,.79,.28,-.45);
            Check(second>.3&&once>.95*weight&&p.Response.Mass<.85*once,
                "Tek ters sonuç yerleşmiş izi koruyor, benzer bağımsız sonuç tekrarlanırsa yeni ölçüm ağırlık kazanıyor");
            double changed=0;
            for(int i=0;i<20;i++)changed=FeatherEncounter(p,.79,.28,-.45);
            Check(changed<-.38&&p.Valid(),"Kalıcı ters geri bildirim tüy beklentisinin işaretini değiştirebiliyor");

            var doc=XDocument.Load(store.FileName);
            var responses=doc.Descendants("TouchPrediction").Descendants("Response").ToArray();
            if(responses.Length!=2||responses.Any(r=>r.Descendants().Any(v=>v.Name.LocalName=="previous")))
                throw new Exception("Geçici tüy karşılaştırması kayda geçti");
            foreach(var r in responses)r.Remove();
            doc.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Feathers.TouchPrediction[0];
            Check(old.Response==null&&old.Bouts==95&&old.Valid(),
                "Eski kayıttan tüy uzunluk ölçeklerine karşılaşma uydurulmuyor");
            var record=copy.Response;var values=record.Products;
            record.Products=new double[0];bool missing=!copy.Valid();
            record.Products=(double[])values.Clone();record.Products[1]=double.NaN;bool bad=!copy.Valid();
            record.Products[1]=record.Mass;record.Products[0]=0;
            Check(missing&&bad&&!copy.Valid(),"Eksik, sonlu olmayan veya birlikte gerçekleşemeyen temas istatistikleri reddediliyor");
            record.Products=values;record.Calibration=null;
            Check(!copy.Valid(),"Hata karşılaştırmasının eksik güven kaydı reddediliyor");
            UnobservedFeatherResponse();
            SweptFeatherForecast();
        }
        static void UnobservedFeatherResponse(){
            var p=new FeatherPrediction();
            for(int i=0;i<32;i++)FeatherEncounter(p,.8,0,.2);
            var touch=new FeatherContact.Reading{Load=.8,Travel=.3};
            var rest=new FeatherContact.Reading();
            var earlier=(double[])p.Response.Products.Clone();
            p.Observe(true,touch,.4,.4,.31,1);
            double original=(1-Math.Exp(-.8))*p.HoldWeight;
            Check(p.ExpectedChange.HasValue&&Near(p.ExpectedChange.Value,original),
                "Yalnız baskı geçmişi görülmemiş bir kayma için ayrıntılı bağlantı sağlayamıyor");
            p.Observe(false,rest,.4,.31,.31,1);
            p.Observe(true,touch,.4,.4,.31,1);p.Observe(true,rest,.4,.31,.31,1);
            p.Observe(true,touch,.01,.01,.01,1);
            p.Observe(true,touch,.4,.4,.31,1);p.Observe(true,rest,.4,.31,.31,1);
            Check(!p.ExpectedChange.HasValue&&p.Bouts==32&&earlier.SequenceEqual(p.Response.Products),
                "Eksik ölçümden veya zayıf başlangıçtan kalan yarım temas ikinci bir örnek olmuyor");
        }
        static void SweptFeatherForecast(){
            var b=Fresh();var f=b.Mind.Feathers;var p=f.TouchPrediction[0];
            b.Time=100;f.Displacement[0]=f.Afferent[0]=.6;
            for(int i=0;i<=100;i++){
                double t=i/25.0;
                var point=FeatherPoint(0,.63+.033*Math.Sin(2*Math.PI*t),t>1&&t<3?.69:0);
                f.Contact.Observe(t,point);f.Contact.Observe(t,point);
                if(i==0||i%25!=0)continue;
                b.Time++;f.Tick(b);
                if(i==75&&(!p.ExpectedChange.HasValue||p.Bouts!=0||p.Response!=null))
                    throw new Exception("Gaga hareketi bitmeden tüy sonucu öğrenildi");
            }
            Check(!p.ExpectedChange.HasValue&&p.Bouts==1&&p.Response!=null&&f.TouchPrediction[1].Response==null&&f.Valid(),
                "Üç boyutlu omuzda her karesi iki kez iletilen kesintisiz gaga yolu bir defa öğreniliyor");
        }
    }
}
