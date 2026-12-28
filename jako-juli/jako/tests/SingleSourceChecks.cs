using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // The flag describes other visible birds, not off-camera speakers.
        // Supply the same confident word decoding even in unrelated audio.
        static void SingleSourceChecks(string dir){
            foreach(bool unrelated in new[]{false,true}){
                int matching=0,stored=0,ready=0,recalls=0;
                for(int j=0;j<48;j++){
                    var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                    int seed=b.Seed;var action=b.Action;
                    for(int i=0;i<6;i++){
                        var clip=VariedUtterance(b,p,100+35*i,20170+71*j+i,false,unrelated,1,12,.035);
                        if(clip!=null&&clip.Distinct)matching++;
                        s.Receive(b,clip,SpeechAxis(1,(i-2)*.025),true);
                    }
                    if(p.Speaker.Encounters>0)stored++;
                    if(p.Speaker.Encounters>=3)ready++;
                    s.Receive(b,SpeechWindow(b,null,330),SpeechAxis(1),true);
                    if(p.Speaker.Recalls>0)recalls++;
                    if(s.Flow.Waiting!=0||Ended(s.Flow)!=7||b.Seed!=seed||b.Action!=action)
                        throw new Exception("Tek yüzle ses sayımı "+j);
                }
                Console.WriteLine("    Tek yüz · ilişkisiz {0} · zaman uyumu {1}/288 · kayıt {2}, yeterli {3}, hatırlama {4}/48",
                    unrelated,matching,stored,ready,recalls);
                Check(unrelated?matching>0&&stored==0&&ready==0&&recalls==0:stored==48&&ready==48&&recalls==48,
                    unrelated?"Tek yüz görünürken ilgisiz konuşma ve rastlantısal tek uyum ses profili oluşturmuyor":
                    "Tek yüzle uyumlu konuşmalar daha sonra yüz görünmezken geri çağırmayı destekliyor");
            }
            SingleSourcePrior();SingleSourceTiming(dir);
        }
        static void SingleSourcePrior(){
            int recovered=0;
            foreach(int misleading in new[]{0,1,2,3,6})for(int k=0;k<16;k++){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                for(int i=0;i<misleading+6;i++){
                    bool other=i<misleading;
                    var clip=VariedUtterance(b,p,100+35*i,31400+23*k+i,false,other,1,12,.035);
                    s.Receive(b,clip,SpeechAxis(other?1:0,.015*(i%5)),true);
                }
                At(b,100+35*(misleading+6));
                if(p.Speaker.Evidence(SpeechAxis(0),b.Time,1)>.12&&p.Speaker.Evidence(SpeechAxis(1),b.Time,1)==0)
                    recovered++;
            }
            Check(recovered==80,"Önce duyulan uyumsuz sesler daha sonra gelen altı uyumlu karşılaşmayı kilitlemiyor");
            int stable=0;
            foreach(int history in new[]{1,2,3,8}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                for(int i=0;i<history;i++)p.Speaker.Learn(SpeechAxis(0),30+i*30,1);
                var trace=p.Speaker;var mean=trace.ProtectedMean;double at=trace.Last;
                int end=300;
                foreach(int id in new[]{5,12,30,72,107,200}){
                    var clip=VariedUtterance(b,p,end,id,false,true,1,12,.035);
                    if(clip==null||clip.Distinct||!clip.Measured)throw new Exception("Ölçülebilir karşı örnek eksik");
                    s.Receive(b,clip,SpeechAxis(0,.35),true);end+=35;
                }
                if(s.Flow[VoiceResult.WeakTiming]==6&&trace.Encounters==history&&trace.ProtectedMean==mean&&
                    trace.Last==at&&trace.Checks==0&&trace.Error==0)stable++;
            }
            Check(stable==4,"Yakın bir sesin zayıf zaman uyumu eski tek eşleşmeyi ya da olgun ortalamayı değiştirmiyor");
            var bird=Fresh();var owner=SpeakerOwner(bird);var sense=bird.Attention.Speaker;
            owner.Speaker.Learn(SpeechAxis(1),30,1);var old=owner.Speaker.ProtectedMean;
            for(int i=0;i<2;i++)sense.Receive(bird,VariedUtterance(bird,owner,100+i*35,i+1,false),SpeechAxis(0),true);
            bool untouched=owner.Speaker.ProtectedMean==old&&owner.Speaker.Encounters==1;
            sense.Receive(bird,VariedUtterance(bird,owner,170,3,false),SpeechAxis(0,.08),true);
            Check(untouched&&owner.Speaker.Encounters==2&&owner.Speaker.Mean.SequenceEqual(SpeechAxis(0).Cells),
                "Eski tek eşleşme iki yeni ses ve bağımsız sınamadan sonra değişiyor, sınama ortalamaya girmiyor");
        }
        static void SingleSourceTiming(string dir){
            var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;var scenes=b.Attention.Language;
            s.Receive(b,SpeechWindow(b,p,60),SpeechAxis(0),true);
            var shortClip=VariedUtterance(b,p,100,12,false,false,1,5,.035);
            var episode=scenes.Begin(b,"test");s.Receive(b,shortClip,SpeechAxis(0,0,115),true);
            scenes.Recognized(b,episode,new List<HeardWord>{Symbol('x')});At(b,108);scenes.Tick(b);
            Check(shortClip!=null&&!shortClip.Measured&&s.Flow[VoiceResult.InsufficientTiming]==2&&
                p.Speaker.Encounters==0&&s.Flow[VoiceResult.Provisional]==0&&MixedWord(b,'x').Voice.Heard==1,
                "Ölçülmeyen veya çok kısa eşzamanlılık ayrı sayılıyor, sözcük yine duyuluyor");
            var v=SpeechAxis(0);
            s.Receive(b,VariedUtterance(b,p,140,1,false),v,true);
            s.Receive(b,VariedUtterance(b,p,175,2,false),v,true);
            var store=new Store(Path.Combine(dir,"aday"));store.Save(b);var saved=Store.Read(store.FileName);
            Check(s.Flow[VoiceResult.Provisional]==2&&saved.People[0].Speaker.Encounters==0&&
                saved.People[0].Speaker.ProtectedMean.Length==0,"Bağımsız kontrol bekleyen iki konuşma diske ses profili olarak yazılmıyor");
            s.Receive(b,VariedUtterance(b,p,210,5,false,true),SpeechAxis(1),true);
            s.Receive(b,VariedUtterance(b,p,214,3,false),v,true);
            Check(s.Flow[VoiceResult.WeakTiming]==1&&p.Speaker.Encounters==2&&s.Flow[VoiceResult.Learned]==1,
                "Uyumsuz ara kesit geçici adayı düşürmüyor ve dört saniye sonraki gerçek doğrulamayı engellemiyor");
        }
    }
}
