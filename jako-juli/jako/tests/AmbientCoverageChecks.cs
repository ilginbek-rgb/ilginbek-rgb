using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static void AmbientCoverageChecks(){
            SimilarCallMatches();
            var shape=SyntheticCallBand(1);
            int cases=0;
            foreach(double gap in new[]{.5,1,5,15,44.5,45,45.5,60})
            for(int phase=0;phase<90;phase++){
                var sounds=new List<PeerCall>();
                for(int i=0;i<5;i++)PeerCall.RecordAmbient(sounds,shape,90+phase*.5+gap*i);
                double expected=1+4*Math.Min(1,gap/45);
                if(!Near(sounds.Single().Strength,expected)||!Near(PeerCall.Evidence(sounds,shape),Math.Min(1,expected/3)))
                    throw new Exception("Ortam sesi başlangıç zamanıyla değişti "+gap+" / "+phase);
                cases++;
            }
            Check(cases==720,"720 dizide başlangıç fazı ortam tahminini etkilemiyor, seyrek bağımsız duyumlar tam ağırlıkta");
            int orders=0;
            for(int i=0;i<4;i++)for(int j=0;j<4;j++)for(int k=0;k<4;k++)for(int l=0;l<4;l++){
                var seq=new[]{i,j,k,l};if(seq.Distinct().Count()!=4)continue;
                var b=Fresh();var f=b.Attention.Flock;var empty=new PeerTrack[0];
                At(b,87);f.Attend(b,empty);At(b,91.25);f.Attend(b,empty);
                foreach(int index in seq){
                    var clock=new WordClock(89.2+index*.5+.28,0,.28,.4);
                    f.Heard(b,f.Listening(b,clock),shape);
                }
                var x=b.Mind.Peers.Ambient.Single();
                if(x.LastVote!=2||x.Votes!=1||!Near(x.Strength,1+1.5/45)||!b.Mind.Peers.Valid())
                    throw new Exception("Gecikmiş kesit ortam kanıtını bozdu");
                orders++;
            }
            Check(orders==24,"Dört kesitin 24 teslim sırasında alıcı aynı ortam ağırlığını ve son zamanı koruyor");
            var memory=new PeerMemory();var peer=new PlumageMemory();memory.Known.Add(peer);
            PeerCall.Record(peer.Calls,shape,1,6);PeerCall.Record(peer.Calls,shape,52,6);
            foreach(double t in new[]{90.2,89.2,90.7,89.7})PeerCall.RecordAmbient(memory.Ambient,shape,t);
            Check(memory.CallOverlap(shape)&&Near(memory.VoiceEvidence(peer,shape),(1-1.5/45)/3),
                "Kısa bir ortam kümesi iki bağımsız ziyarette duyulan çağrı izini bastırmıyor");
            PeerCall.RecordAmbient(memory.Ambient,shape,135.7);
            Check(!memory.CallOverlap(shape)&&memory.VoiceEvidence(peer,shape)==0&&peer.Calls.Single().Votes==2,
                "Bağımsız ortam tekrarı kuşa özgülüğü azaltıyor, ziyaret belleği korunuyor");
            var rng=new Random(7853);int compared=0;
            for(int run=0;run<4096;run++){
                var a=new double[48];a[0]=40+rng.NextDouble()*100;
                for(int i=1;i<a.Length;i++)a[i]=a[i-1]+(i%5==0?39+14*rng.NextDouble():.4+3.6*rng.NextDouble());
                var ordered=a.Select(t=>(long)Math.Round(t*Acoustics.Rate)).ToArray();
                long expected=AmbientCoverage.Span;
                for(int i=1;i<a.Length;i++)expected+=Math.Min(AmbientCoverage.Span,ordered[i]-ordered[i-1]);
                var sounds=new List<PeerCall>();
                foreach(var item in a.Select(t=>new{t=t,arrival=t+8*rng.NextDouble()}).OrderBy(e=>e.arrival))
                    PeerCall.RecordAmbient(sounds,shape,item.t);
                if(sounds.Single().Coverage.Samples!=expected||!PeerCall.Valid(sounds,12,true))
                    throw new Exception("Gecikmiş ortam birleşimi "+run);
                compared+=a.Length;
            }
            Check(compared==196608,"4096 × 48 gecikmeli sesin toplam desteği sıralı aralık birleşimiyle örnek düzeyinde aynı");
            AmbientShapes(shape);
            AmbientPersistence(shape);
            VisitSpectralMemory();
        }

        static void VisitSpectralMemory(){
            var calls=new List<PeerCall>();
            var reference=ShiftedCall(80);
            var changed=ShiftedCall(81);
            PeerCall.Record(calls,reference,1,6);
            var call=calls.Single();
            Check(call.VisitMean==null&&PeerCall.Valid(calls,6),"Önceki çağrı biçimi tek başına geçerli bir ziyaret izi");
            PeerCall.Record(calls,changed,2,6);
            Check(call.Shape.SequenceEqual(reference)&&call.VisitMean[2]==80.25,
                "Tek ziyarette bir basamaktan küçük tayf değişikliği kesirli olarak korunuyor");
            var serializer=new XmlSerializer(typeof(PeerCall));var xml=new StringWriter();
            serializer.Serialize(xml,call);
            var restored=new List<PeerCall>{(PeerCall)serializer.Deserialize(new StringReader(xml.ToString()))};
            foreach(var list in new[]{calls,restored}){
                for(int visit=3;visit<=8;visit++){
                    PeerCall.Record(list,changed,visit,6);
                    PeerCall.Record(list,reference,visit,6);
                    PeerCall.Record(list,reference,visit-1,6);
                }
            }
            Check(call.Votes==8&&restored[0].Votes==8&&call.Shape.SequenceEqual(changed)&&
                restored[0].Shape.SequenceEqual(changed)&&call.VisitMean.SequenceEqual(restored[0].VisitMean),
                "İki banttaki zıt değişim bağımsız ziyaretlerle birikiyor, eski ve yinelenen ziyaretler izi oynatmıyor");
            for(int visit=9;visit<=16;visit++)PeerCall.Record(restored,reference,visit,6);
            Check(restored[0].Shape.SequenceEqual(reference)&&PeerCall.Valid(restored,6)&&PeerCall.Valid(calls,6),
                "Sonraki karşılaşmalar önceki yöndeki tayf öğrenmesini tersine çevirebiliyor");
            var copy=restored[0].Snapshot();copy.VisitMean[1]=double.NaN;
            Check(!PeerCall.Valid(new List<PeerCall>{copy},6)&&PeerCall.Valid(restored,6),
                "Geçersiz kesirli ses kaydı reddediliyor ve kopyadaki değişim asıl belleğe geçmiyor");
        }

        static void SimilarCallMatches(){
            int cases=0;
            foreach(bool ambient in new[]{false,true})foreach(bool reverse in new[]{false,true})
            for(int phase=0;phase<PeerCall.Phases;phase++)foreach(int sign in new[]{-1,0,1}){
                int bin=phase*PeerCall.Bands+3;
                Func<int,byte[]> shape=shift=>{
                    var values=new byte[PeerCall.Phases*PeerCall.Bands];
                    for(int i=0;i<PeerCall.Phases;i++){
                        values[i*PeerCall.Bands+3]=128;values[i*PeerCall.Bands+4]=127;
                    }
                    values[bin]=(byte)(128+shift);values[bin+1]=(byte)(127-shift);return values;
                };
                Action<List<PeerCall>,byte[],double> hear=(list,input,at)=>{
                    if(ambient)PeerCall.RecordAmbient(list,input,at);else PeerCall.Record(list,input,at,6);
                };
                Func<int,PeerCall> learn=shift=>{
                    var list=new List<PeerCall>();hear(list,shape(0),45);hear(list,shape(shift),90);
                    return list.Single();
                };
                var low=learn(-1);var high=learn(1);var inputShape=shape(sign);
                if(!low.Shape.SequenceEqual(high.Shape))throw new Exception("Testte yuvarlanmış çağrıların aynı olması gerekiyor");
                double lowDistance=2*Math.Abs(sign+.25)/(2*255*PeerCall.Phases);
                double highDistance=2*Math.Abs(sign-.25)/(2*255*PeerCall.Phases);
                if(Math.Abs(low.Distance(inputShape)-lowDistance)>1e-12||Math.Abs(high.Distance(inputShape)-highDistance)>1e-12)
                    throw new Exception("Çağrı tanımada öğrenilmiş kesirli tayf kayboldu");
                var listOrder=reverse?new List<PeerCall>{high,low}:new List<PeerCall>{low,high};
                double expected=(2.0/3)*(1-Math.Min(lowDistance,highDistance)/.42);
                if(!Near(PeerCall.Evidence(listOrder,inputShape),expected))throw new Exception("Çağrı ipucunun gücü ölçülen tayfla uyuşmadı");
                hear(listOrder,inputShape,135);
                if(listOrder.Count!=2||low.Strength!=(sign<0?3:2)||high.Strength!=(sign>0?3:2)||
                    !PeerCall.Valid(listOrder,ambient?12:6,ambient))throw new Exception("Yakın ya da ayırt edilemeyen çağrıda yanlış iz güçlendi");
                cases++;
            }
            Check(cases==36,"36 çağrı dizisinde öğrenilmiş ince tayf farkı en yakın izi ayırıyor, eşit kanıt listedeki ilk izi güçlendirmiyor");
        }
        static void AmbientShapes(byte[] shape){
            var shifted=(byte[])shape.Clone();
            for(int i=0;i<PeerCall.Phases;i++){
                shifted[i*PeerCall.Bands+1]=175;shifted[i*PeerCall.Bands+2]=80;
            }
            var sparse=new List<PeerCall>();var dense=new List<PeerCall>();
            PeerCall.RecordAmbient(sparse,shape,90);PeerCall.RecordAmbient(dense,shape,90);
            for(int i=1;i<=180;i++){
                PeerCall.RecordAmbient(dense,shifted,90+i*.5);
                if(i%90==0)PeerCall.RecordAmbient(sparse,shifted,90+i*.5);
            }
            var c=dense.Single();
            Check(sparse.Single().Shape.SequenceEqual(c.Shape)&&c.Shape[2]==35&&c.Strength==3&&
                Near(c.Coverage.Mean[2],35),"Sabit değişim 180 sık ve iki seyrek sunumda aynı şablona ulaşıyor");
            var before=(double[])c.Coverage.Mean.Clone();
            foreach(double at in new[]{180,179.5,0,-2,double.NaN,double.PositiveInfinity,1.1e12})
                PeerCall.RecordAmbient(dense,shape,at);
            PeerCall.RecordAmbient(dense,new byte[2],181);PeerCall.RecordAmbient(dense,null,182);
            PeerCall.RecordAmbient(dense,SyntheticCallBand(8),180);
            Check(dense.Count==2&&dense[1].Strength==1&&c.Strength==3&&before.SequenceEqual(c.Coverage.Mean),
                "Örtülü ya da bozuk ses şablonu sürüklemiyor, farklı biçimin kendi zamanı var");
            for(int i=1;i<=105;i++)PeerCall.RecordAmbient(dense,shifted,180+45*i);
            PeerCall.RecordAmbient(dense,shape,180+45*106);
            Check(c.Strength==100&&c.Shape[2]==60&&PeerCall.Valid(dense,12,true),
                "Doygun ortam izi biçim değişikliğini izlemeyi sürdürüyor");
            var visitor=new List<PeerCall>();
            foreach(double visit in new[]{101.5,101.5,110.25})PeerCall.Record(visitor,shape,visit,6);
            Check(visitor.Single().Coverage==null&&visitor[0].Votes==2&&visitor[0].LastVote==110.25&&
                PeerCall.Valid(visitor,6)&&!PeerCall.Valid(dense,6),"Bireysel ziyaret sayımı ortam sürelerinden ayrı kalıyor");
        }

        static void AmbientPersistence(byte[] shape){
            var serializer=new XmlSerializer(typeof(PeerCall));
            var sounds=new List<PeerCall>();
            PeerCall.Record(sounds,shape,0,12);PeerCall.Record(sounds,shape,1,12);
            var xml=new StringWriter();serializer.Serialize(xml,sounds[0]);
            sounds[0]=(PeerCall)serializer.Deserialize(new StringReader(xml.ToString()));
            Check(!xml.ToString().Contains("Coverage")&&sounds[0].Strength==2&&PeerCall.Valid(sounds,12,true),
                "Eski ortam kaydı ek zaman verisi olmadan aynı ağırlıkta okunuyor");
            PeerCall.RecordAmbient(sounds,shape,44);
            bool olderIgnored=sounds[0].Coverage==null;
            PeerCall.RecordAmbient(sounds,shape,90.5);
            Check(olderIgnored&&Near(sounds[0].Strength,2+.5/45),"Eski kaydın son aralığından yalnız kesin yeni süre ekleniyor");
            PeerCall.RecordAmbient(sounds,shape,139);
            var changed=(byte[])shape.Clone();changed[1]=185;changed[2]=70;
            PeerCall.RecordAmbient(sounds,changed,139.5);
            xml=new StringWriter();serializer.Serialize(xml,sounds[0]);
            var copy=new List<PeerCall>{(PeerCall)serializer.Deserialize(new StringReader(xml.ToString()))};
            foreach(var list in new[]{sounds,copy}){
                PeerCall.RecordAmbient(list,changed,139.5);
                PeerCall.RecordAmbient(list,changed,132);
                PeerCall.RecordAmbient(list,changed,147.5);
            }
            var c=copy[0];var coverage=c.Coverage;
            Check(Near(c.Strength,3+12.5/45)&&c.Strength==sounds[0].Strength&&c.Shape.SequenceEqual(sounds[0].Shape)&&
                coverage.Mean.SequenceEqual(sounds[0].Coverage.Mean)&&PeerCall.Valid(copy,12,true),
                "Yeniden okunan geç kesit önceki aralığın sonuna kadar katkı yapıyor, kesirli şablon korunuyor");
            long total=coverage.Samples;coverage.Samples=0;bool rejected=!PeerCall.Valid(copy,12,true);
            coverage.Samples=total;coverage.PriorEnd=coverage.From+1;rejected&=!PeerCall.Valid(copy,12,true);
            coverage.PriorEnd=0;coverage.Mean[0]=double.NaN;rejected&=!PeerCall.Valid(copy,12,true);
            coverage.Mean[0]=17;rejected&=!PeerCall.Valid(copy,12,true);
            Check(rejected,"Bozuk aralık, toplam ve görünür şablonla tutarsız kesirli iz reddediliyor");
        }
    }
}
