using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class AmbientEvent
        {
            internal double End,Arrival;
            internal byte[] Shape;
        }
        static byte[] ShiftedCall(int amount){
            var shape=SyntheticCallBand(1);
            for(int p=0;p<PeerCall.Phases;p++){
                shape[p*PeerCall.Bands+1]=(byte)(255-amount);
                shape[p*PeerCall.Bands+2]=(byte)amount;
            }
            return shape;
        }
        static bool SameAmbient(List<PeerCall> actual,List<PeerCall> expected){
            if(actual.Count!=expected.Count||!PeerCall.Valid(actual,true))return false;
            for(int i=0;i<actual.Count;i++){
                var x=actual[i];var y=expected[i];
                if(x.LastVote!=y.LastVote||x.Strength!=y.Strength||!x.Shape.SequenceEqual(y.Shape))return false;
                var a=x.Coverage;var b=y.Coverage;
                if(a==null||b==null){if(a!=b)return false;continue;}
                if(a.From!=b.From||a.Through!=b.Through||a.PriorEnd!=b.PriorEnd||
                    a.Samples!=b.Samples||!a.Mean.SequenceEqual(b.Mean))return false;
            }
            return true;
        }
        static void AmbientOrderChecks(){
            int cases=0;
            foreach(bool defer in new[]{false,true})
            foreach(var shifts in new[]{new[]{0,24,48,72},new[]{0,80,160,80}}){
                var expected=new List<PeerCall>();
                for(int i=0;i<4;i++)PeerCall.RecordAmbient(expected,ShiftedCall(shifts[i]),89.2+.5*i);
                for(int i=0;i<4;i++)for(int j=0;j<4;j++)for(int k=0;k<4;k++)for(int l=0;l<4;l++){
                    var order=new[]{i,j,k,l};if(order.Distinct().Count()!=4)continue;
                    var b=Fresh();var f=b.Attention.Flock;var empty=new PeerTrack[0];
                    At(b,87);f.Attend(b,empty);At(b,91.25);if(!defer)f.Attend(b,empty);
                    int seed=b.Seed;var action=b.Action;
                    foreach(int index in order){
                        var clock=new WordClock(89.2+.5*index+.28,0,.28,.4);
                        var shape=ShiftedCall(shifts[index]);
                        f.Heard(b,f.Listening(b,clock),shape);
                        Array.Clear(shape,0,shape.Length);
                    }
                    if(defer)f.Attend(b,empty);
                    if(!SameAmbient(b.Mind.Peers.Ambient,expected)||b.Seed!=seed||b.Action!=action||
                        b.Mind.Peers.Known.Count!=0||expected.Count!=(shifts[2]==160?2:1))
                        throw new Exception("Geç ortam sesi şablonu veya sınıfı değiştirdi "+defer+" / "+shifts[2]);
                    cases++;
                }
            }
            Check(cases==96,"96 alıcı sırasında değişen ses biçimi ve farklı iki küme görsel onay gecikse de aynı kalıyor");
            var rng=new Random(7853);int compared=0;
            for(int run=0;run<4096;run++){
                var events=new List<AmbientEvent>();double t=45+rng.NextDouble()*60;
                for(int i=0;i<48;i++){
                    t+=i%5==0?39+14*rng.NextDouble():.4+3.6*rng.NextDouble();
                    events.Add(new AmbientEvent{End=Math.Round(t*Acoustics.Rate)/Acoustics.Rate,
                        Arrival=t+8*rng.NextDouble(),Shape=ShiftedCall(rng.Next(0,81))});
                }
                var expected=new List<PeerCall>();var actual=new List<PeerCall>();var timeline=new AmbientTimeline();
                foreach(var e in events)PeerCall.RecordAmbient(expected,e.Shape,e.End);
                foreach(var e in events.OrderBy(x=>x.Arrival))timeline.Observe(actual,e.Shape,e.End-.4,e.End);
                if(!SameAmbient(actual,expected))throw new Exception("Sıralı biçimle uyuşmayan akış "+run);
                compared+=events.Count;
            }
            Check(compared==196608,"4096 gecikmeli dizide 36 bandın kesirli ortalaması, biçim ve destek süreleri sıralı alımla aynı");
            AmbientCompetitors();
            AmbientWindowEdges();
            AmbientSnapshotChecks();
        }

        static void AmbientCompetitors(){
            var rng=new Random(715);int matches=0,positive=0;
            var known=new PlumageMemory();
            PeerCall.Record(known.Calls,ShiftedCall(0),1);PeerCall.Record(known.Calls,ShiftedCall(0),2);
            for(int run=0;run<2048;run++){
                var expected=new PeerMemory();var actual=new PeerMemory();var timeline=new AmbientTimeline();
                expected.Known.Add(known);actual.Known.Add(known);
                var events=new List<AmbientEvent>();double t=100;
                for(int i=0;i<32;i++){
                    t+=i%10==0?46:.25+.5*rng.NextDouble();
                    var e=new AmbientEvent{End=t,Arrival=t+8*rng.NextDouble(),Shape=ShiftedCall(40*rng.Next(7))};
                    events.Add(e);
                    PeerCall.RecordAmbient(expected.Ambient,e.Shape,e.End);
                }
                foreach(var e in events.OrderBy(x=>x.Arrival)){
                    timeline.Advance(e.Arrival);
                    timeline.Observe(actual.Ambient,e.Shape,e.End-.2,e.End);
                }
                if(!SameAmbient(actual.Ambient,expected.Ambient))throw new Exception("Ortam kümeleri ayrıştı "+run);
                for(int band=0;band<=32;band+=8){
                    var probe=ShiftedCall(band);bool overlap=expected.CallOverlap(probe);
                    if(overlap)positive++;
                    if(actual.CallOverlap(probe)==overlap)matches++;
                }
            }
            Check(matches==10240&&positive>0&&positive<matches&&known.Calls.Single().Votes==2,
                "2048 farklı ortamda çağrıyla örtüşen ve örtüşmeyen 10240 sınama sıralı alımla uyuşuyor");
        }

        static void AmbientWindowEdges(){
            var actual=new List<PeerCall>();var timeline=new AmbientTimeline();var expected=new List<PeerCall>();
            timeline.Observe(actual,ShiftedCall(80),107.7,108);
            timeline.Observe(actual,ShiftedCall(5),120,120);
            timeline.Observe(actual,ShiftedCall(5),120,double.NaN);
            timeline.Observe(actual,new byte[0],119,120);
            timeline.Observe(actual,ShiftedCall(0),99.7,100);
            timeline.Observe(actual,ShiftedCall(70),99.7,100);
            timeline.Observe(actual,SyntheticCallBand(9),99.7,100-SampleTime);
            PeerCall.RecordAmbient(expected,ShiftedCall(0),100);PeerCall.RecordAmbient(expected,ShiftedCall(80),108);
            Check(timeline.Pending==2&&SameAmbient(actual,expected),
                "Sekiz saniye dahil, bir örnek daha geç veri ve aynı aralığın tekrarı dışarıda kalıyor");
            timeline.Advance(108+SampleTime);
            bool partial=timeline.Pending==1;
            timeline.Observe(actual,ShiftedCall(40),103,103.5);
            expected.Clear();
            PeerCall.RecordAmbient(expected,ShiftedCall(0),100);
            PeerCall.RecordAmbient(expected,ShiftedCall(40),103.5);
            PeerCall.RecordAmbient(expected,ShiftedCall(80),108);
            timeline.Advance(116+SampleTime);
            Check(partial&&timeline.Pending==0&&SameAmbient(actual,expected),
                "Eski bölüm sabitlenince geciken ara ses doğru katkıyı yapıyor, sessizlikte geçici izler bırakılıyor");
            timeline.Clear();actual.Clear();expected.Clear();
            for(int i=0;i<1200;i++){
                int j=i^1;
                double end=200+j*.02;
                timeline.Observe(actual,ShiftedCall((j*7)%81),end-.01,end);
                PeerCall.RecordAmbient(expected,ShiftedCall((i*7)%81),200+i*.02);
                if(timeline.Pending>401)throw new Exception("Sık duyum penceresi büyüdü");
            }
            Check(timeline.Pending==401&&SameAmbient(actual,expected),
                "Saniyede 50 yapay duyumda ters çiftler sıralı sonuç veriyor ve yalnızca son sekiz saniye kalıyor");
            timeline.Clear();actual.Clear();
            timeline.Observe(actual,ShiftedCall(80),249.8,250);
            timeline.Observe(actual,ShiftedCall(0),249.1,250);
            Check(actual.Single().Shape[2]==0&&actual[0].Strength==1,
                "Aynı anda biten kesitlerde başlangıç sırası belirleyici, ek süre yazılmıyor");
        }

        static void AmbientSnapshotChecks(){
            var memory=new PeerMemory();var actual=memory.Ambient;var expected=new List<PeerCall>();
            var timeline=new AmbientTimeline();
            for(int i=0;i<12;i++){
                PeerCall.RecordAmbient(actual,SyntheticCallBand(i),45+i);
                PeerCall.RecordAmbient(expected,SyntheticCallBand(i),45+i);
            }
            var other=ShiftedCall(128);
            timeline.Observe(actual,other,100.5,101);
            timeline.Observe(actual,SyntheticCallBand(0),99.5,100);
            PeerCall.RecordAmbient(expected,SyntheticCallBand(0),100);
            PeerCall.RecordAmbient(expected,other,101);
            Check(SameAmbient(actual,expected)&&actual.Count==13&&actual[0].Votes==2&&actual.Last().Shape.SequenceEqual(other),
                "Geciken ilk ses kendi izini güçlendiriyor ve on üçüncü ses diğer izleri silmiyor");
            var serializer=new XmlSerializer(typeof(PeerMemory));var xml=new StringWriter();
            serializer.Serialize(xml,memory);
            var restored=(PeerMemory)serializer.Deserialize(new StringReader(xml.ToString()));
            var resumed=new AmbientTimeline();
            timeline.Clear();var after=new StringWriter();serializer.Serialize(after,memory);
            foreach(double end in new[]{103.0,102.0,170.0}){
                var shape=ShiftedCall(end==102?105:151);
                timeline.Observe(actual,shape,end-.3,end);
                resumed.Observe(restored.Ambient,shape,end-.3,end);
            }
            Check(xml.ToString()==after.ToString()&&restored.Valid()&&SameAmbient(restored.Ambient,actual),
                "XML yalnızca güncel toplamı taşıyor, yeni oturumdaki gecikmeli sesler aynı biçimi oluşturuyor");
            var separate=new List<PeerCall>();
            resumed.Observe(separate,ShiftedCall(8),20,20.5);
            resumed.Observe(separate,ShiftedCall(32),19,19.5);
            Check(separate.Single().Shape[2]==32&&resumed.Pending==2&&SameAmbient(restored.Ambient,actual),
                "Başka belleğe geçiş önceki geçici izleri yeni ortama taşımıyor");
        }
    }
}
