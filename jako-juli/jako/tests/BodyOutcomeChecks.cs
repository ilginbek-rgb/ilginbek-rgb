using System;
using System.IO;
using System.Linq;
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
            b.Water=water?7:21;b.Fatigue=water?.25:.75;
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
            b.Water=28-b.Water;b.Fatigue=1-b.Fatigue;
            double[] after=BodyOutcomes.Read(b);
            if(!Near(initial[1],after[2])||!Near(initial[2],after[1]))throw new Exception("Unbalanced test");
            for(int n=0;n<copies;n++)trace.Outcome(circuit,2,start+3,0,1,0,b);
            if(trace.BodyExpectation(start+3)!=null)throw new Exception("Expired body forecast");
            return frozen;
        }
        // Separate random streams from the exploratory run. Mode 3 has
        // frequent relief but the cue carries no information about it.
        static void BodyDiscriminationChecks(){
            for(int mode=0;mode<4;mode++){
                int shown=0,matched=0,total=0;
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
                            if(prediction!=null&&(prediction.Trusted&2)!=0){
                                shown++;if((prediction.Specific[1]>0)==eases)matched++;
                            }
                        }
                        a[1]=b[2]=eases?.65:.35;b[1]=a[2]=eases?.35:.65;
                        memory.Observe(cue,0,step,.7,1,default(OutcomeForecast),prediction,a,b);
                    }
                    if(!memory.Valid())throw new Exception("Invalid outcome record");
                }
                Console.WriteLine("    Beden dizisi {0} · gösterim {1}/{2}, aynı yönde {3}",mode,shown,total,matched);
                bool ok=mode==1?shown==total&&matched==total:
                    mode==2?shown>total/20&&matched>.7*shown:shown<total/100;
                Check(ok,new[]{"Bağımsız sonuçlarda seyrek beklenti","Ayrışan iki bedensel sonuç",
                    "Kısmi ilişkide yön ve kapsama","Yaygın değişim tek başına güven vermiyor"}[mode]);
            }
        }
        static void BodyOutcomeChecks(string dir){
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
                    !Near(read.Specific[1],.5)||!Near(read.Specific[2],-.5)||!net.Valid()||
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
