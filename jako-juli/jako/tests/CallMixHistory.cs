using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent reference in unit mass per third. Overlap with
        // a new, wider call is read directly from the smaller shares.
        static double[] MixShares(byte[] shape){
            var result=new double[shape.Length];
            for(int i=0;i<shape.Length;i+=PeerCall.Bands){
                double total=shape.Skip(i).Take(PeerCall.Bands).Sum(x=>(int)x);
                for(int j=i;j<i+PeerCall.Bands;j++)result[j]=shape[j]/total;
            }
            return result;
        }
        static void CallMixHistory(){
            var random=new Random(627936);
            int steps=0,probes=0;
            double worst=0,absolute=0;
            foreach(bool room in new[]{false,true})for(int run=0;run<256;run++){
                var calls=new List<PeerCall>();
                long at=0;
                var expected=new double[PeerCall.Bands*PeerCall.Phases];
                for(int i=0;i<32;i++){
                    int gap=random.Next(1,60*Acoustics.Rate);
                    at+=gap;
                    double gain=i==0?1:room?1-Math.Pow(.75,Math.Min(1,gap/(double)AmbientCoverage.Span)):.25;
                    var widths=Enumerable.Range(0,3).Select(k=>random.Next(5,8)).ToArray();
                    var input=BalanceShape(widths,run%10,0,random.Next(-3,4));
                    var shares=MixShares(input);
                    for(int j=0;j<shares.Length;j++)expected[j]=(1-gain)*expected[j]+gain*shares[j];
                    if(room)PeerCall.RecordAmbient(calls,input,at/(double)Acoustics.Rate);
                    else PeerCall.Record(calls,input,i);
                    if(calls.Count!=1||!PeerCall.Valid(calls,room))throw new Exception("Mixed call history lost");
                    steps++;
                }
                for(int shift=-2;shift<=2;shift++){
                    var query=BalanceShape(new[]{8,8,8},(run+10+shift)%10);
                    double d=1-expected.Zip(MixShares(query),Math.Min).Sum()/PeerCall.Phases;
                    double error=Math.Abs(d-calls[0].Distance(query));
                    worst=Math.Max(worst,error);absolute+=error;probes++;
                }
            }
            Console.WriteLine("    Call history updates {0} probes {1} distance error mean {2:E7} max {3:E7}",
                steps,probes,absolute/probes,worst);
            Check(steps==16384&&probes==2560&&worst<1e-13,
                "512 yapay ses geçmişinde yeni çağrıların uzaklığı bağımsız bant payı hesabıyla uyuşuyor");
        }

        // Keep the room library and the visitor library separate.
        // Equal support and equal distances leave no source advantage.
        static void CallMixRivals(){
            int comparisons=0,advantage=0,controls=0;
            double largest=0;
            for(int rotation=0;rotation<10;rotation++)
            for(int left=0;left<8;left++)for(int right=0;right<8;right++)
            foreach(int side in new[]{-1,1}){
                var memory=new PeerMemory();
                var peer=new PlumageMemory();memory.Known.Add(peer);
                PeerCall.Record(peer.Calls,MixSpectrum(rotation,side),45);
                PeerCall.Record(peer.Calls,MixSpectrum(rotation,side,side<0?left:right),90);
                PeerCall.RecordAmbient(memory.Ambient,MixSpectrum(rotation,-side),45);
                PeerCall.RecordAmbient(memory.Ambient,MixSpectrum(rotation,-side,side<0?right:left),90);
                double extra=memory.VoiceEvidence(peer,MixSpectrum(rotation,0));
                comparisons++;
                if(extra>1e-14)advantage++;
                largest=Math.Max(largest,extra);
                for(int phase=1;phase<=3;phase++){
                    double away=memory.VoiceEvidence(peer,MixSpectrum(rotation,0,-1,side*phase));
                    double toward=memory.VoiceEvidence(peer,MixSpectrum(rotation,0,-1,-side*phase));
                    if(away==0&&toward>1e-14)controls++;
                }
            }
            Console.WriteLine("    Call source comparisons {0} positive {1} max {2:E7} controls {3}",
                comparisons,advantage,largest,controls);
            Check(comparisons==1280&&advantage==0&&controls==3840,
                "1.280 eşleşmede ortam ile ziyaret aynı kanıtı taşıyor. Bir bant zayıflayınca ayırt edici fark korunuyor");
        }

        static void CallMixPersistence(){
            var first=MixSpectrum(0,-1);
            var next=MixSpectrum(0,-1,5);
            var query=MixSpectrum(0,0);
            var serializer=new XmlSerializer(typeof(PeerCall));
            Func<PeerCall,PeerCall> restore=c=>{
                var text=new StringWriter();
                serializer.Serialize(text,c);
                return (PeerCall)serializer.Deserialize(new StringReader(text.ToString()));
            };
            var dense=new List<PeerCall>();
            var sparse=new List<PeerCall>();
            PeerCall.RecordAmbient(dense,first,45);
            PeerCall.RecordAmbient(sparse,first,45);
            PeerCall.RecordAmbient(sparse,next,90);
            for(int k=1;k<=180;k++){
                PeerCall.RecordAmbient(dense,next,45+.25*k);
                if(k==91)dense[0]=restore(dense[0]);
            }
            Check(dense.Single().Strength==2&&dense[0].Shape.SequenceEqual(sparse.Single().Shape)&&
                dense[0].Coverage.Mean.Zip(sparse[0].Coverage.Mean,(x,y)=>Math.Abs(x-y)).Max()<1e-11&&
                Math.Abs(dense[0].Distance(query)-.3125)<1e-13&&PeerCall.Valid(dense,true),
                "Aynı süre 180 parçaya bölündüğünde ve kayıt yeniden açıldığında bant payları korunuyor");

            // A legacy fractional mean is already learned evidence. Read
            // it as-is, then apply one normalized update on the next visit.
            var prior=first.Zip(next,(x,y)=>.75*x+.25*y).ToArray();
            var legacy=new PeerCall{Shape=Array.ConvertAll(prior,AmbientCoverage.Rounded),
                Votes=2,LastVote=90,VisitMean=prior};
            var calls=new List<PeerCall>{restore(legacy)};
            PeerCall.Record(calls,first,90);
            if(!prior.SequenceEqual(calls[0].VisitMean))throw new Exception("Rewrote a previous visit");
            double distance=calls[0].Distance(first);
            PeerCall.Record(calls,first,135);
            var saved=restore(calls.Single());
            Check(distance>0&&Math.Abs(saved.Distance(first)-.75*distance)<1e-14&&
                saved.Votes==3&&saved.VisitMean.SequenceEqual(calls[0].VisitMean)&&PeerCall.Valid(calls),
                "Eski kesirli ses belleği geriye dönük değişmiyor. Yeni ziyaret yalnız kalan farkın dörtte birini öğreniyor");

            var blank=(byte[])first.Clone();
            Array.Clear(blank,PeerCall.Bands,PeerCall.Bands);
            int preserved=0;
            foreach(bool room in new[]{true,false}){
                var entries=new List<PeerCall>();double when=0;
                foreach(var shape in new[]{blank,first,blank}){
                    when+=45;
                    if(room)PeerCall.RecordAmbient(entries,shape,when);
                    else PeerCall.Record(entries,shape,when);
                }
                var entry=entries.Single();
                var mean=room?entry.Coverage.Mean:entry.VisitMean;
                for(int i=0;i<first.Length;i++)
                    if(mean[i]!=(i/PeerCall.Bands==1?.1875:1)*first[i])throw new Exception("Blank third");
                if(PeerCall.Valid(entries,room))preserved++;
            }
            Check(preserved==2,"Eski kayıttaki boş zaman dilimi diğer iki bölümün paylarını etkilemiyor");
        }
    }
}
