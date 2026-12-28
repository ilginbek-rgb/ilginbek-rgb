using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Any two codes differ in at least two of the three phases.
        // Transfer 32/255 of each peak to its neighbour only at readout.
        static byte[] RepertoireShape(int index,int shift=0){
            int width=PeerCall.Bands,a=index/width,b=index%width;
            var shape=new byte[PeerCall.Phases*width];
            int[] peaks={a,b,(a+b)%width};
            for(int i=0;i<peaks.Length;i++){
                shape[i*width+peaks[i]]=(byte)(255-shift);
                shape[i*width+(peaks[i]+1)%width]=(byte)shift;
            }
            return shape;
        }

        static void CallRepertoireChecks(string dir){
            const int size=PeerCall.Bands*PeerCall.Bands;
            double expected=1-(32/255.0)/.42;
            foreach(bool reverse in new[]{false,true}){
                var bird=Fresh();bird.Time=150000;
                var memory=bird.Mind.Peers;
                var peer=new PlumageMemory{Colors=Grey(0,0).Colors};
                memory.Known.Add(peer);
                var room=new List<PeerCall>();
                for(int n=0;n<size;n++){
                    var shape=RepertoireShape(reverse?size-1-n:n);
                    for(int i=0;i<3;i++){
                        double visit=1+180*n+60*i;
                        PeerCall.Record(peer.Calls,shape,visit);
                        PeerCall.Record(peer.Calls,shape,visit);
                        PeerCall.RecordAmbient(room,shape,100000+visit);
                    }
                    Array.Clear(shape,0,shape.Length);
                }
                int visits=0,background=0,transfer=0;
                for(int i=0;i<size;i++){
                    var known=RepertoireShape(i);
                    if(PeerCall.Evidence(peer.Calls,known)==1)visits++;
                    if(PeerCall.Evidence(room,known)==1)background++;
                    if(Near(memory.VoiceEvidence(peer,RepertoireShape(i,32)),expected))transfer++;
                }
                Check(visits==size&&background==size&&transfer==size&&peer.Calls.Count==size&&room.Count==size&&
                    peer.Calls.All(c=>c.Votes==3)&&room.All(c=>c.Strength==3),
                    "Ayrık ses izleri · ziyaret "+visits+" · ortam "+background+" · yeni örnek "+transfer+" · ters "+reverse);
                memory.Ambient.AddRange(room);
                Check(Enumerable.Range(0,size).All(i=>memory.VoiceEvidence(peer,RepertoireShape(i,32))==0)&&
                    !memory.CallOverlap(RepertoireShape(0))&&!memory.CallOverlap(RepertoireShape(size-1)),
                    "Tüm sesler ortamda da öğrenildiğinde eski ve yeni izler bireye özgü sayılmıyor · ters "+reverse);

                var store=new Store(Path.Combine(dir,reverse?"calls-reversed":"calls"));
                store.Save(bird);
                var restored=Store.Read(store.FileName).Mind.Peers;
                var calls=restored.Known.Single().Calls;
                Check(restored.Valid()&&SameAmbient(restored.Ambient,room)&&calls.Count==size&&
                    calls.Zip(peer.Calls,(x,y)=>x.LastVote==y.LastVote&&x.Votes==y.Votes&&x.Shape.SequenceEqual(y.Shape)).All(v=>v),
                    "Ziyaret ve ortam izleri kendi zamanlarıyla birlikte geri açılıyor · ters "+reverse);
                calls.Last().Shape=new byte[1];
                Check(!restored.Valid(),"Uzun listenin en sonundaki bozuk iz de reddediliyor · ters "+reverse);
            }

            AmbientRepertoireReplay(size);
            // The common sound used to lose its room competitor when twelve
            // unrelated observations displaced it. No new peer visit occurred.
            var peers=new PeerMemory();var match=new PlumageMemory();
            peers.Known.Add(match);
            for(int i=0;i<3;i++){
                PeerCall.Record(match.Calls,RepertoireShape(0),i*60);
                PeerCall.RecordAmbient(peers.Ambient,RepertoireShape(0),200+i*60);
            }
            for(int i=1;i<=12;i++)for(int j=0;j<3;j++)
                PeerCall.RecordAmbient(peers.Ambient,RepertoireShape(i),400+i*180+j*60);
            Check(peers.VoiceEvidence(match,RepertoireShape(0))==0&&!peers.CallOverlap(RepertoireShape(0)),
                "On üçüncü oda sesi ortak bir sesi tek bir kuşa özgü hâle getirmiyor");
        }

        static void AmbientRepertoireReplay(int size){
            var current=new List<PeerCall>();
            for(int i=0;i<size;i++)PeerCall.RecordAmbient(current,RepertoireShape(i),40);
            var original=current.ToArray();
            var sorted=current.ConvertAll(c=>c.Snapshot());
            var timeline=new AmbientTimeline();
            timeline.Observe(current,RepertoireShape(0,20),99.7,100);
            timeline.Observe(current,RepertoireShape(1,12),98.7,99);
            timeline.Advance(107.5); // Only the earlier event leaves the replay window.
            timeline.Observe(current,RepertoireShape(1,28),99.5,99.8);
            PeerCall.RecordAmbient(sorted,RepertoireShape(1,12),99);
            PeerCall.RecordAmbient(sorted,RepertoireShape(1,28),99.8);
            PeerCall.RecordAmbient(sorted,RepertoireShape(0,20),100);
            Check(timeline.Pending==2&&SameAmbient(current,sorted)&&
                original.All(c=>c.Strength==1)&&original.Skip(2).SequenceEqual(current.Skip(2)),
                "Geciken sesler sıralı sonuç veriyor, önceki toplam ve değişmeyen 142 iz yerinde kalıyor");

            int queries=0;
            for(int i=0;i<size;i++)foreach(int shift in new[]{0,32,89,145}){
                var query=RepertoireShape(i,shift);
                double full=current.Max(c=>Math.Min(1,c.Strength/3)*Math.Max(0,1-c.Distance(query)/.42));
                if(PeerCall.Evidence(current,query)!=full)throw new Exception("En güçlü işitsel kanıt değişti");
                queries++;
            }
            Check(queries==576&&PeerCall.Evidence(current,new byte[1])==0,
                "576 sorguda üst sınırla atlanan karşılaştırmalar tam taramayla aynı kanıtı veriyor");
        }
    }
}
