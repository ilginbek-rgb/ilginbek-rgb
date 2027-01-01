using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static string BodyXml(BodyOutcomes memory){
            using(var output=new StringWriter()){
                new XmlSerializer(typeof(BodyOutcomes)).Serialize(output,memory);
                return output.ToString();
            }
        }
        // Change two loads by equal and opposite amounts. Their aggregate
        // is exactly zero in all test conditions. The model sees no labels.
        static BodyPrediction BodyEpisode(SensoryCircuit circuit,int cue,double start,bool water,
            int hz=20,int copies=1,bool drop=false,bool muted=false){
            var trace=new SensoryTrace();var b=Fresh();
            b.Water=14;b.Fatigue=.5;
            double[] initial=BodyOutcomes.Read(b);
            BodyPrediction frozen=null;
            for(int step=0;step<=3*hz;step++){
                double now=start+(double)step/hz;
                int active=step>=hz&&step<2*hz?1<<cue:0;
                for(int n=0;n<copies;n++){
                    if(muted&&step>2*hz)trace.OwnVoice(now);
                    else trace.Sample(circuit,now,active,1);
                }
                if(step==2*hz){
                    frozen=trace.BodyExpectation(now);
                    trace.Prepare(now,.7);trace.Selected(2,now,b);
                    if(drop)trace.Clear();
                }
            }
            double low=.25,high=Math.Sqrt(.4375);
            b.Water=28*(1-(water?low:high));b.Fatigue=water?high:low;
            double[] after=BodyOutcomes.Read(b);
            if(!Near(initial[1],initial[2])||!Near(initial[1]*initial[1]+initial[2]*initial[2],
                after[1]*after[1]+after[2]*after[2]))throw new Exception("Unbalanced test");
            for(int n=0;n<copies;n++)trace.Outcome(circuit,2,start+3,0,1,0,b);
            if(trace.BodyExpectation(start+3)!=null)throw new Exception("Expired body forecast");
            return frozen;
        }
        // Separate random streams from the exploratory run. Mode 3 has
        // frequent relief but the cue carries no information about it.
        static void BodyDiscriminationChecks(){
            // Repeat identical cue and outcome sequences. In layout 0
            // the starting levels alone reveal the future direction.
            // In layouts 1 and 2, the starts are independent of direction.
            for(int layout=0;layout<3;layout++)for(int mode=0;mode<4;mode++){
                int raw=0,shown=0,matched=0,total=0;
                for(int series=0;series<64;series++){
                    var random=new Random(99317+series);var memory=new AffectiveMemory();
                    var a=new double[7];var b=new double[7];
                    for(int step=0;step<320;step++){
                        int cue=random.Next(2);
                        var prediction=memory.Body==null?null:memory.Body.Predict(cue);
                        bool eases=mode==0?random.Next(2)==0:mode==1?cue==1:
                            mode==2?random.NextDouble()<(cue==1?.8:.2):random.NextDouble()<.91;
                        if(step>=100){
                            total++;
                            if(prediction!=null&&(prediction.CueOnly&2)!=0)raw++;
                            if(prediction!=null&&(prediction.Trusted&2)!=0){
                                shown++;if((prediction.Specific[1]>0)==eases)matched++;
                            }
                        }
                        a[1]=b[2]=eases?.65:.35;b[1]=a[2]=eases?.35:.65;
                        if(layout>0){
                            double q=layout==1?.5:(step%2==0?.4:.6);
                            a[1]=a[2]=Math.Sqrt(q);
                            b[1]=Math.Sqrt(q+(eases?-.30:.30));b[2]=Math.Sqrt(q+(eases?.30:-.30));
                        }
                        memory.Observe(cue,0,step,.7,1,default(OutcomeForecast),prediction,a,b);
                    }
                    if(!memory.Valid())throw new Exception("Invalid outcome record");
                }
                Console.WriteLine("    Başlangıç {0} · dizi {1} · önce {2}, gösterim {3}/{4}, aynı yönde {5}",
                    layout,mode,raw,shown,total,matched);
                bool ok=layout==0?shown==0&&raw>0:mode==1?shown==total&&matched==total:
                    mode==2?shown>total/20&&matched>.7*shown:shown<total/100;
                Check(ok&&shown<=raw,layout==0?"Başlangıç düzeyi sonucu öngörünce ek duyusal kanıt sayılmıyor · "+mode:
                    new[]{"Bağımsız sonuçlarda seyrek beklenti","Ayrışan iki bedensel sonuç",
                    "Kısmi ilişkide yön ve kapsama","Yaygın değişim tek başına güven vermiyor"}[mode]);
            }
        }
        static void BodyFitChecks(){
            // Directly refit from the complete sequence, centering the
            // observations instead of using the online raw moments.
            var fit=new BodyStartEstimate();
            var x=new double[96];var y=new double[96];var w=new double[96];
            int comparisons=0;
            for(int i=0;i<x.Length;i++){
                x[i]=(i*37%97)/96.0;y[i]=.6*(1-x[i])+.4*(i*73%97)/96.0;
                double rate=.03+.01*(i*17%32);
                for(int j=0;j<i;j++)w[j]*=1-rate;
                w[i]=rate;
                fit.Learn(x[i],y[i],rate);
                double total=w.Sum();
                if(!fit.Valid()||!Near(fit.Mass,total))throw new Exception("Invalid running fit");
                if(total<.35){
                    if(fit.Change(.5)!=null)throw new Exception("Insufficient prior evidence");
                    continue;
                }
                double a=0,b=0,cross=0,spread=0;
                for(int j=0;j<=i;j++){a+=w[j]*x[j]/total;b+=w[j]*y[j]/total;}
                for(int j=0;j<=i;j++){
                    cross+=w[j]*(x[j]-a)*(y[j]-b);
                    spread+=w[j]*(x[j]-a)*(x[j]-a);
                }
                foreach(double initial in new[]{.1,.5,.9}){
                    double end=Math.Max(0,Math.Min(1,b+cross*(initial-a)/spread));
                    if(Math.Abs(fit.Change(initial).Value-initial+end)>1e-10)throw new Exception("Inconsistent body estimate");
                    comparisons++;
                }
            }
            Check(comparisons>270,"Değişken öğrenme hızında başlangıç modeli bağımsız ağırlıklı hesapla uyuşuyor");
        }
        static void BodyStartChecks(){
            BodyFitChecks();
            // Thirst follows its own initial level. Initial thirst ALSO
            // identifies the cue and so predicts the direction of stress.
            var m=new AffectiveMemory();
            var a=new double[7];var b=new double[7];
            for(int i=0;i<120;i++){
                bool even=i%2==0;
                int cue=even?SoundCue:FaceCue;
                double x=even?.75:.25,y=i%4<2?.3:.7;
                a[1]=Math.Sqrt(x);b[1]=Math.Sqrt(1-x);
                a[5]=Math.Sqrt(y);b[5]=Math.Sqrt(y+(even?-.2:.2));
                var prior=m.Body==null?null:m.Body.Predict(cue);
                m.Observe(cue,0,i,.7,1,default(OutcomeForecast),prior,a,b);
            }
            int rawErrors=0,probes=0;
            string history=BodyXml(m.Body);
            foreach(int cue in new[]{SoundCue,FaceCue})foreach(double x in new[]{.4,.6}){
                var p=m.Body.Predict(cue);
                double change=2*x-1;
                if(Math.Sign(p.Specific[1])!=Math.Sign(change))rawErrors++;
                if(p.CueOnly!=34||p.OwnStart!=32||p.Trusted!=0||!Near(p.Start[1].Change(x).Value,change)||
                    !Near(p.Specific[5],cue==SoundCue?.2:-.2))throw new Exception("Start and cue not separated");
                var test=new double[7];test[1]=Math.Sqrt(x);test[5]=Math.Sqrt(.5);
                if(!(Math.Abs(p.Context.Change(test,5)-.8*(x-.5))<1e-8))throw new Exception("Wrong pooled stress fit");
                probes++;
            }
            Check(probes==4&&rawErrors==2&&history==BodyXml(m.Body),
                "İki yeni başlangıç düzeyinde ilk susuzluk hem kendi değişimini hem stres yönünü açıklayabiliyor");
            var frozen=m.Body.Predict(SoundCue);
            b[1]=a[1];
            m.Observe(SoundCue,0,120,.7,1,default(OutcomeForecast),frozen,a,b);
            Check(Near(frozen.Start[1].Change(.25).Value,-.5)&&!Near(m.Body.Start[1].Change(.25).Value,-.5),
                "Başlangıç modeli yeni ölçümle güncellenirken önceki öngörü sabit kalıyor");
            var xml=XDocument.Parse(history);
            xml.Descendants("Coupling").Remove();xml.Descendants("PairContext").Remove();
            xml.Descendants("AgainstProducts").Remove();xml.Descendants("Products").Remove();
            xml.Descendants("AgainstContext").Remove();xml.Descendants("Context").Remove();
            BodyOutcomes earlier;
            using(var reader=xml.CreateReader())earlier=(BodyOutcomes)new XmlSerializer(typeof(BodyOutcomes)).Deserialize(reader);
            var one=earlier.Predict(SoundCue);
            Check(earlier.Valid(120)&&one.OwnStart==32&&one.Trusted==0&&earlier.Context==null,
                "Önceki tek değişkenli puanlar korunuyor, ortak beden karşılaştırması geçmişe yazılmıyor");
            var resumed=new AffectiveMemory{Body=earlier,Episodes=120};
            resumed.Observe(SoundCue,0,121,.7,1,default(OutcomeForecast),one,a,b);
            Check(resumed.Valid()&&NearToe(earlier.Context.Mass,.7*.19)&&
                earlier.Paths.All(p=>p.AgainstContext.All(x=>x==null))&&
                earlier.Paths.Single(p=>p.Cue==SoundCue).Events==61,
                "Eski kaydın ilk yeni gözlemi yalnız yeni beden verisiyle başlıyor, sahte başarı puanı üretmiyor");
            xml.Descendants("AgainstStart").Remove();xml.Descendants("Start").Remove();
            BodyOutcomes old;
            using(var reader=xml.CreateReader())old=(BodyOutcomes)new XmlSerializer(typeof(BodyOutcomes)).Deserialize(reader);
            var priorOnly=old.Predict(SoundCue);
            Check(old.Valid(120)&&priorOnly.CueOnly==34&&priorOnly.Trusted==0&&old.Start[1].Mass==0,
                "Eski kayıtta duyusal izler korunuyor, başlangıç karşılaştırması uydurulmuyor");
            var damaged=m.Body.Paths[0].AgainstStart[5];
            double saved=damaged.Advantage;damaged.Advantage=double.NaN;
            if(m.Valid())throw new Exception("Damaged comparison");
            damaged.Advantage=saved;
            var context=m.Body.Context;m.Body.Context=null;
            if(m.Valid())throw new Exception("Context score without its model");
            m.Body.Context=context;
            m.Body.Start[1].XY=1;
            Check(!m.Valid(),"Geçersiz karşılaştırma ve imkânsız ortak moment reddediliyor");
        }
        static void BodyOutcomeChecks(string dir){
            BodyCreditChecks();
            BodyStartChecks();
            BodyContextChecks();
            BodyProductChecks();
            BodyCouplingChecks();
            BodyDiscriminationChecks();
            string reference=null;
            var net=new SensoryCircuit();
            foreach(int hz in new[]{10,20,40,80}){
                net=new SensoryCircuit();
                for(int i=0;i<80;i++){
                    bool side=i%2==0;
                    var trial=BodyEpisode(net,side?FaceCue:SoundCue,i*4,side,hz,hz==10?1:4);
                    if(i<4&&trial!=null&&trial.Trusted!=0)throw new Exception("Premature body prediction");
                }
                var map=net.Affect.Body;
                var read=map.Predict(FaceCue);
                string text=CareReading.BodyExpectationLine(read);
                if(read.Trusted!=6||map.Predict(SoundCue).Trusted!=6||
                    !text.Contains("susuzluk azalabilir")||!text.Contains("yorgunluk artabilir")||
                    !Near(read.Specific[1],.1875)||!Near(read.Specific[2],-.1875)||!net.Valid()||
                    net.Affect.Episodes!=80||net.Affect.Tone!=0||net.Affect.Activation!=0||
                    net.Consequences.Any(x=>x!=0))throw new Exception("Mixed outcome "+text);
                string xml=BodyXml(map);
                if(reference!=null&&reference!=xml)throw new Exception("Sampling cadence changed the pattern");
                reference=xml;
            }
            Check(true,"Karşıt ihtiyaçlar toplam sıfırken ayrışıyor · 10–80 Hz ve yinelenen karelerde aynı iz");
            var old=net.Affect.Body.Predict(FaceCue);
            BodyEpisode(net,FaceCue,320,false,20,1,true);
            Check(reference==BodyXml(net.Affect.Body),"Kesinti bedensel sonuç üretmiyor");
            var held=BodyEpisode(net,FaceCue,324,false,20,1,false,true);
            Check(held.Specific.SequenceEqual(old.Specific)&&!held.Specific.SequenceEqual(net.Affect.Body.Predict(FaceCue).Specific),
                "Beklenti önceden sabit, kendi sesi sırasında bedenden gelen sonuç bir kez işleniyor");
            for(int i=0;i<40;i++)BodyEpisode(net,FaceCue,328+i*4,false);
            Check(net.Affect.Body.Predict(FaceCue).Trusted==0,"Yinelenen ters sonuçlarda eski beklenti geri çekiliyor");
            var same=new SensoryCircuit();var solo=new SensoryCircuit();
            for(int i=0;i<80;i++){
                BodyEpisode(same,i%2==0?FaceCue:SoundCue,i*4,true);
                BodyEpisode(solo,FaceCue,i*4,true);
            }
            Check(same.Affect.Body.Predict(FaceCue).Trusted==0&&solo.Affect.Body.Predict(FaceCue)==null,
                "Ortak değişim ve tek ipucu özgül bir bedensel beklentiye yetmiyor");
            var b=Fresh();b.Time=510;b.Mind.Senses=net;
            var store=new Store(dir);store.Save(b);
            var copy=Store.Read(store.FileName);
            Check(BodyXml(copy.Mind.Senses.Affect.Body)==BodyXml(net.Affect.Body),
                "Yalnız yön ve kanıt istatistikleriyle kayıt geri okunuyor");
            var invalid=copy.Mind.Senses.Affect.Body;var row=invalid.Paths[0];
            invalid.Paths.Add(row);
            if(copy.Mind.Valid())throw new Exception("Duplicate cue");
            invalid.Paths.RemoveAt(2);
            row.Rising[1]=double.NaN;
            if(copy.Mind.Valid())throw new Exception("Damaged evidence");
            var values=BodyOutcomes.Read(b);
            var history=BodyXml(net.Affect.Body);
            values[2]=double.PositiveInfinity;
            BodyOutcomes.Record(net.Affect,FaceCue,held,values,BodyOutcomes.Read(b),.1);
            Check(history==BodyXml(net.Affect.Body),"Eksik veya bozuk bir bedensel veri örüntüye eklenmiyor");
            var normal=ContactSubject(new SensoryCircuit(),355,ContactSite.Beak);
            normal.Mind.Decide(normal);
            for(int i=4;i<=13;i++)normal.Attention.Sequence.OwnVoice(100+i*.1);
            normal.Time=101;normal.Water=28;normal.Stress=.25;normal.Mind.Feathers.Afferent[1]=.5;
            normal.Mind.Learn(normal);
            var actual=normal.Mind.Senses.Affect.Body.Paths.Single();
            Check(actual.Cue==BeakCue&&actual.Events==1&&actual.Easing[1]>0&&actual.Rising[5]>0&&actual.Rising[6]>0,
                "Karar sonrasında susuzluk, stres ve tüy duyusu ayrı algı yollarına ulaşıyor");
            var trained=new SensoryCircuit();
            for(int i=0;i<80;i++)BodyEpisode(trained,i%2==0?HeadCue:SoundCue,i*4,i%2==0);
            int mismatches=0,visible=0;
            for(int i=1;i<=128;i++){
                var a=new SensoryCircuit();var c=new SensoryCircuit();
                c.Affect.Body=trained.Affect.Body;c.Affect.Episodes=a.Affect.Episodes=trained.Affect.Episodes;
                var first=ContactSubject(a,i,ContactSite.Head);var next=ContactSubject(c,i,ContactSite.Head);
                var forecast=next.Attention.Sequence.BodyExpectation(next.ObservationTime);
                if(forecast!=null&&forecast.Trusted==6)visible++;
                if(first.Mind.Decide(first)!=next.Mind.Decide(next)||first.Seed!=next.Seed)mismatches++;
            }
            Check(visible==128&&mismatches==0,"128 eşlenmiş seçimde etkin beden beklentisi eylemi veya rastgele sayı durumunu değiştirmiyor");
        }
    }
}
