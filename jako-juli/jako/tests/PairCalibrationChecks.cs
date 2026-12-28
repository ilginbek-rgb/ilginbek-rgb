using System;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Distinct unordered detector-class pairs, disjoint from PairStimuli.
        // The labels and visual relations are specified independently.
        static RoomItem[] NovelComparison(int k,int cell){
            int hue=k%3,shape=(k+k/3)%3;
            return new[]{Cutout(2+k%17,hue,shape,72),
                Cutout(52+k/17,(hue+1-(cell&1))%3,(shape+1-(cell>>1))%3,90)};
        }
        // Forecast from the utterance alone before presenting each new
        // pair. Vary one dimension, keep the other relation reliable.
        // Interleave familiar pairs with unchanged associations.
        static double[] ChangingPairs(string label,Func<int,double> probability,int seed,int rows){
            double error=0,late=0,other=0,early=0;int tested=0;
            var bank=Enumerable.Range(0,15).Select(k=>
                Enumerable.Range(0,4).Select(c=>PairStimuli(k,c)).ToArray()).ToArray();
            for(int j=0;j<rows;j++){
                var bird=Fresh();PairSeries(bird,22);
                var action=bird.Action;var intent=bird.Mind.Intention;int random=bird.Seed;
                int axis=(j/2)%2,bit=1<<axis,direction=j%2==0?1:-1;
                char word="badc"[axis*2+(direction>0?1:0)];
                var rng=new Random(seed+397*j);
                for(int k=0;k<56;k++){
                    bool same=rng.Next(2)==0;
                    string phrase=word.ToString()+(axis==0?(same?"c":"d"):(same?"a":"b"));
                    double value=PairCue(bird,phrase,axis)*direction;
                    double unaffected=PairCue(bird,phrase,1-axis)*(same?1:-1);
                    bool hit=rng.NextDouble()<probability(k);
                    int cell=(same?(3^bit):0)|((direction>0)==hit?bit:0);
                    var items=NovelComparison(k,cell);
                    if(k%2==0)Array.Reverse(items);
                    double d=value-(hit?1:-1);
                    error+=d*d;
                    other+=unaffected;
                    if(k>=28&&k<42)early+=value;
                    if(k>=42)late+=value;
                    FieldTrial(bird,items,k%3==0?phrase+phrase:phrase,k%4==0);
                    int familiar=1+rng.Next(3);
                    for(int r=0;r<familiar;r++)for(int c=0;c<4;c++)
                        FieldTrial(bird,bank[(3*k+r)%15][c],((c&1)==1?"a":"b")+((c&2)==2?"c":"d")+"z");
                }
                var e=Learned(bird,word).PairLink.Transfer;
                if(e!=null)tested+=e.Trials[2*axis+(direction>0?1:0)];
                if(!bird.Mind.Language.Valid(bird.ObservationTime)||action!=bird.Action||bird.Seed!=random||
                    bird.Mind.Intention!=intent||bird.VocalMotif!=0)throw new Exception("Kayıt veya seçim değişti");
            }
            Console.WriteLine("    {0} · n {1} · {2:F6} {3:F6} {4:F6} {5:F6}",label,tested,error/(56*rows),
                early/(14*rows),late/(14*rows),other/(56*rows));
            return new[]{error/(56*rows),early/(14*rows),late/(14*rows),other/(56*rows),(double)tested};
        }
        static void ChangingPairChecks(){
            const int seed=151343,rows=4;
            var repaired=ChangingPairs("geri dönüş",k=>k<28?0:1,seed,rows);
            var lost=ChangingPairs("tersine dönüş",k=>k<28?1:0,seed,rows);
            var cycles=ChangingPairs("yinelenen değişim",k=>(k/14)%2,seed,rows);
            Check(repaired[0]<.69&&repaired[1]>.40&&repaired[2]>.75&&lost[1]<.2&&lost[2]==0,
                "Yeni çiftlerde değişen ilişki geri gelen kanıtla daha erken toparlanıyor, tersine döndüğünde sönüyor");
            Check(cycles[0]<.89&&new[]{repaired,lost,cycles}.All(x=>x[3]>.8&&x[4]==56*rows),
                "Üç ayrı geçmiş türünde sağlam kalan öteki boyut ve dört bağımsız yön korunuyor");

            var supported=new PairTransferEvidence();var contradicted=new PairTransferEvidence();
            for(int j=0;j<36;j++){
                supported.Score(0,j>=30);contradicted.Score(0,j>=30);
            }
            supported.Score(0,true);contradicted.Score(0,false);
            double renewed=supported.Reliability(0),rejected=contradicted.Reliability(0);
            supported.Order=contradicted.Order=null;
            Check(renewed>supported.Reliability(0)+.35&&rejected==contradicted.Reliability(0),
                "Ayrılan son çift değişimi destekliyorsa güven toparlanıyor, çelişkide eski hesap korunuyor");
        }
        static void PairOrderChecks(string path,Bird original,Bird restored){
            var ev=Learned(original,'a').PairLink.Transfer;
            var saved=Learned(restored,'a').PairLink.Transfer;
            var memory=restored.Mind.Language;
            uint order=saved.Order[1];
            Check(saved.Order.SequenceEqual(ev.Order)&&order>=(1u<<24)&&order<(1u<<25)&&
                saved.Order[0]==0&&saved.Order[2]==0&&saved.Order[3]==0,
                "Sıra belleği tek yönde son 24 ilk karşılaşmayı koruyor, toplam gözlem sayısı ayrı kalıyor");
            var untouched=(uint[])saved.Order.Clone();
            for(int i=0;i<20;i++)PairCue(restored,"aa",0);
            FieldTrial(restored,NovelComparison(0,1),"aa",true);
            Check(saved.Order.SequenceEqual(untouched)&&saved.Trials[1]==48,
                "Yeniden okuma ve tanıdık çiftin değişen görüntüsü ilk karşılaşma sırasına girmiyor");
            foreach(uint bad in new[]{1u,1u<<25,uint.MaxValue,order^1u}){
                saved.Order[1]=bad;
                if(memory.Valid(restored.ObservationTime))throw new Exception("Bozuk sonuç sırası kabul edildi");
            }
            saved.Order[1]=order;
            double trace=saved.Recent[1];saved.Recent[1]+=.8;
            bool refused=!memory.Valid(restored.ObservationTime);
            saved.Recent[1]=trace;saved.Order=new uint[3];
            refused&=!memory.Valid(restored.ObservationTime);
            saved.Order=untouched;
            Check(refused&&memory.Valid(restored.ObservationTime),
                "İşaret biti, kanal sayısı ve yakın geçmişle çelişen sıralama denetleniyor");

            var doc=XDocument.Load(path);
            // A pre-order file predates the companion bits as well.
            doc.Descendants("Transfer").Attributes("OtherCue").Remove();
            doc.Descendants("Transfer").Attributes("Order").Remove();doc.Save(path);
            var prior=Store.Read(path);
            var legacy=Learned(prior,'a').PairLink.Transfer;
            if(legacy.Order!=null||!legacy.Trials.SequenceEqual(ev.Trials)||!legacy.Correct.SequenceEqual(ev.Correct)||
                !legacy.Recent.SequenceEqual(ev.Recent))throw new Exception("Geçmişe sonuç eklendi");
            FieldTrial(prior,NovelComparison(48,1),"ad");
            Check(legacy.Trials[1]==49&&legacy.Order[1]==3&&prior.Mind.Language.Valid(prior.ObservationTime),
                "Eski kayıttan açılışta yalnız sonraki bağımsız karşılaşmanın sırası biliniyor");
        }

        static void CompanionPairChecks(string dir){
            var bank=Enumerable.Range(0,15).Select(k=>
                Enumerable.Range(0,4).Select(c=>PairStimuli(k,c)).ToArray()).ToArray();
            int cases=0;
            for(int axis=0;axis<2;axis++)foreach(bool equal in new[]{true,false})
            foreach(bool reversed in new[]{true,false}){
                var b=Fresh();PairSeries(b,22);
                var action=b.Action;var seed=b.Seed;var intent=b.Mind.Intention;
                int channel=2*axis+(equal?1:0),sign=equal?1:-1,bit=1<<axis;
                string main="badc"[channel].ToString();
                string weak=main+(axis==0?(reversed?"d":"c"):(reversed?"b":"a"));
                string strong=main+(axis==0?(reversed?"c":"d"):(reversed?"a":"b"));
                // Only first attempts with one of two accompanying cues fail.
                // Keep the familiar examples equally reliable throughout.
                for(int k=0;k<24;k++){
                    bool rare=k%4==1;
                    int cell=(equal!=rare?bit:0)|(rare!=reversed?3^bit:0);
                    var items=NovelComparison(k,cell);
                    string phrase=rare?weak:strong;
                    if(k%2==1)Array.Reverse(items);
                    FieldTrial(b,items,k%3==0?phrase+phrase:phrase,k%5==0);
                    for(int r=0;r<2;r++)for(int c=0;c<4;c++)
                        FieldTrial(b,bank[(2*k+r)%15][c],((c&1)==1?"a":"b")+((c&2)==2?"c":"d")+"z");
                }
                var e=Learned(b,main[0]).PairLink.Transfer;
                double plain=sign*PairCue(b,main,axis),limited=sign*PairCue(b,weak,axis);
                var seq=(ulong[])e.OtherCue.Clone();
                if(e.Trials[channel]!=24||e.Correct[channel]!=18||plain<.45||limited<0||limited>.01||
                   !Near(sign*PairCue(b,strong,axis),plain)||!Near(sign*PairCue(b,weak+strong,axis),plain)||
                   !Near(sign*PairCue(b,new string(weak.Reverse().ToArray())+weak,axis),limited)||
                   !Near(PairCue(b,weak,1-axis),PairCue(b,weak.Substring(1),1-axis)))
                    throw new Exception("Bağlam, sözcük veya ikinci özellik karıştı · "+weak);
                if(cases==0)CompanionStorage(dir,b,plain,limited);
                int correct=(equal?bit:0)|(!reversed?3^bit:0);
                FieldTrial(b,NovelComparison(1,correct),weak+weak,true);
                if(e.Trials[channel]!=24||!seq.SequenceEqual(e.OtherCue)||sign*PairCue(b,weak,axis)>.01)
                    throw new Exception("Tanıdık çift aktarım sayacını değiştirdi");
                FieldTrial(b,NovelComparison(24,correct),weak);
                if(e.Trials[channel]!=25||e.Correct[channel]!=19||sign*PairCue(b,weak,axis)<.4||
                    !Near(PairCue(b,weak,axis),PairCue(b,main,axis))||!b.Mind.Language.Valid(b.ObservationTime)||
                    action!=b.Action||seed!=b.Seed||intent!=b.Mind.Intention||b.VocalMotif!=0)
                    throw new Exception("Yeni kanıt veya karar durumu değişti");
                cases++;
            }
            Check(cases==8,"Sekiz geçmişte yalnız sorunlu eşlikçiyle güven azalıyor, tanıdık tekrar etkilemiyor, yeni doğrulama güveni geri getiriyor");
            CompanionWindowChecks();
        }

        static void CompanionStorage(string dir,Bird b,double plain,double limited){
            var store=new Store(dir);store.Save(b);
            var copy=Store.Read(store.FileName);var e=Learned(copy,'a').PairLink.Transfer;
            var saved=e.OtherCue;var language=copy.Mind.Language;double now=copy.ObservationTime;
            Check(saved.SequenceEqual(Learned(b,'a').PairLink.Transfer.OtherCue)&&
                Near(PairCue(copy,"ad",0),limited)&&Near(PairCue(copy,"ac",0),plain),
                "Yeniden açılışta ilk karşılaşmanın işitsel bağlamı ve sonucu birlikte korunuyor");
            var doc=XDocument.Load(store.FileName);
            doc.Descendants("Transfer").Attributes("OtherCue").Remove();doc.Save(store.FileName);
            var legacy=Store.Read(store.FileName);var old=Learned(legacy,'a').PairLink.Transfer;
            bool absent=old.OtherCue==null&&old.Order.SequenceEqual(e.Order)&&Near(PairCue(legacy,"ad",0),plain);
            FieldTrial(legacy,NovelComparison(24,1),"ad");
            Check(absent&&old.OtherCue[1]==1&&old.Trials[1]==25&&legacy.Mind.Language.Valid(legacy.ObservationTime),
                "Eşlikçi kaydı olmayan eski geçmişe ses uydurulmuyor, yeni kayıt kendi sonucuyla başlıyor");
            e.OtherCue=new ulong[3];bool invalid=!language.Valid(now);
            e.OtherCue=(ulong[])saved.Clone();e.OtherCue[1]|=3;
            invalid&=!language.Valid(now);
            e.OtherCue[1]=saved[1]|(1UL<<48);
            invalid&=!language.Valid(now);
            e.OtherCue[1]=saved[1];e.OtherCue[0]=1;
            invalid&=!language.Valid(now);e.OtherCue=saved;
            Check(invalid&&language.Valid(now),"Eksik kanal, çelişkili eşlikçi ve sonucu olmayan ek sıra kayıtta reddediliyor");
        }

        static void CompanionWindowChecks(){
            var b=Fresh();PairSeries(b,22);var scene=b.Attention.Language;
            for(int n=0;n<6;n++){
                double at=b.ObservationTime+24;
                PresentField(b,NovelComparison(n,1),at-1.25);
                var item=scene.Begin(b,"d",clock:new WordClock(at,0,0,1.5));
                var words=new System.Collections.Generic.List<HeardWord>();
                if(n==1)words.Add(TimedSymbol('d',.01,.14)); // Before the view
                if(n==2)words.Add(PartialMention(.32));     // Missing speech
                if(n==3)words.Add(TimedSymbol('c',.28,.45)); // Conflicting cue
                if(n!=1&&n!=4)words.Add(TimedSymbol('d',.54,.81));
                words.Add(TimedSymbol('a',.86,1.10));
                scene.Recognized(b,item,words);
                At(b,at+9);scene.Tick(b);CameraView(b,new RoomItem[0]);
            }
            var e=Learned(b,'a').PairLink.Transfer;
            Check(e.Trials[1]==6&&e.OtherCue[1]==((1UL<<10)|1)&&b.Mind.Language.Valid(b.ObservationTime),
                "Altı ilk karşılaşmada erken, eksik, çelişkili ve tek sözcüklü sesler eşlikçi sayılmıyor");
            var blocked=new PairTransferEvidence();var changing=new PairTransferEvidence();
            for(int n=0;n<24;n++){
                blocked.Score(0,n<18,n<18?1:-1);
                changing.Score(0,n<18,n%2==0?1:-1);
            }
            Check(blocked.WithCue(0,-1,.6)==.6&&changing.WithCue(0,-1,.6)==.6,
                "Sırayla gelen iki ses kümesi ve ortak zaman değişimi tek başına bağlam kanıtı oluşturmuyor");
        }

        static void CompanionIntervalChecks(string dir){
            // A single interval may cross the centre of a history, or it
            // may be the complement of the queried cue. Hold the last
            // miss out and leave room for subsequent unrelated trials.
            int checkedWindows=0;
            for(int channel=0;channel<4;channel++)foreach(int sign in new[]{-1,1})
            foreach(bool outside in new[]{false,true})for(int start=0;start<19;start++)
            for(int end=start+1;end<=19;end++){
                var e=new PairTransferEvidence();
                for(int k=0;k<19;k++){
                    bool weak=(k>=start&&k<end)!=outside;
                    e.Score(channel,!weak,weak?sign:-sign);
                }
                e.Score(channel,false,sign);
                for(int k=0;k<4;k++)e.Score(channel,true,-sign);
                if(e.WithCue(channel,sign,.6)!=.6)
                    throw new Exception("Tek dönem eşlikçiye yazıldı "+channel+" "+start+" "+end);
                checkedWindows++;
            }
            Check(checkedWindows==3040,"3.040 zaman aralığında tek başarı veya hata dönemi işitsel bağlamı zayıflatmıyor");

            var scattered=new PairTransferEvidence();var holes=new PairTransferEvidence();
            var earlier=new PairTransferEvidence();
            for(int k=0;k<20;k++){
                bool miss=k>=7&&k<=11||k==19;
                // The same cue also succeeded outside the period.
                earlier.Score(1,!miss,miss||k==3?-1:1);
                holes.Score(1,!miss,k==9||k==10?0:miss?-1:1);
                bool isolated=k%4==1||k==19;
                scattered.Score(1,!isolated,isolated?-1:1);
            }
            Check(earlier.WithCue(1,-1,.6)==.6&&holes.WithCue(1,-1,.6)==.6&&
                scattered.WithCue(1,-1,.6)<.01&&scattered.WithCue(1,1,.6)==.6,
                "Eksik eşlikçiler bir dönemi ikiye ayırmıyor, ayrı zamanlardaki karşılaştırmalar ayırt ediliyor");

            var b=Fresh();PairSeries(b,22);
            var seed=b.Seed;var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
            var bank=Enumerable.Range(0,15).Select(k=>
                Enumerable.Range(0,4).Select(c=>PairStimuli(k,c)).ToArray()).ToArray();
            Action<int,bool> present=(k,weak)=>{
                var pair=NovelComparison(k,weak?2:1);
                if(k%2==1)Array.Reverse(pair);
                FieldTrial(b,pair,weak?"acac":"ad",k%3==0);
                for(int row=0;row<2;row++)for(int c=0;c<4;c++)
                    FieldTrial(b,bank[(2*k+row)%15][c],((c&1)==1?"a":"b")+((c&2)==2?"c":"d")+"z");
            };
            for(int k=0;k<24;k++)present(k,k>=7&&k<=11||k==19);
            var record=Learned(b,'a').PairLink.Transfer;
            double plain=PairCue(b,"a",0);
            var store=new Store(dir);store.Save(b);
            var restored=Store.Read(store.FileName);
            Check(record.Trials[1]==24&&record.Correct[1]==18&&plain>.45&&Near(plain,PairCue(b,"ca",0))&&
                Near(plain,PairCue(restored,"acac",0))&&Near(PairCue(b,"ac",1),PairCue(b,"c",1)),
                "Renk hataları tek dönemde toplanınca yeni çifte aktarım ve yeniden okuma aynı güveni koruyor");
            // New, interleaved first presentations can separate the two
            // explanations without any correction or cue from the reader.
            for(int k=24;k<48;k++)present(k,k%4==1);
            Check(record.Trials[1]==48&&PairCue(b,"a",0)>.45&&PairCue(b,"ac",0)<.01&&
                seed==b.Seed&&action==b.Action&&goal==b.Target&&intent==b.Mind.Intention&&b.VocalMotif==0&&
                b.Mind.Language.Valid(b.ObservationTime),
                "Yeni çiftlerde dağılan hatalar yalnız ilgili eşlikçinin aktarımını değiştiriyor");
        }

        static void CompanionCoverageChecks(string dir){
            int compared=0,expired=0;
            // In one history the weak cue recurs in both halves. In the
            // other all its earlier failures belong to the older half.
            foreach(string order in new[]{"101110111010","10111001111110"})
            for(int channel=0;channel<4;channel++)foreach(int sign in new[]{-1,1}){
                var known=new PairTransferEvidence();
                foreach(char bit in order)known.Score(channel,bit=='1',bit=='1'?-sign:sign);
                double expected=known.WithCue(channel,sign,.6);
                if(order.Length==12?expected>=.1:expected!=.6)
                    throw new Exception("Karşılaştırılabilir iki dönemin kanıtı karıştı");
                for(int at=0;at<=order.Length;at++)foreach(bool hit in new[]{false,true}){
                    var e=new PairTransferEvidence();
                    for(int i=0;i<order.Length+1;i++){
                        if(i==at)for(int j=order.Length;j<24;j++)e.Score(channel,hit);
                        if(i<order.Length)e.Score(channel,order[i]=='1',order[i]=='1'?-sign:sign);
                    }
                    var bits=e.Order[channel];var cues=e.OtherCue[channel];
                    if(e.WithCue(channel,sign,.6)!=expected||e.WithCue(channel,-sign,.6)!=.6||
                        e.WithCue(channel,0,.6)!=.6||e.Order[channel]!=bits||e.OtherCue[channel]!=cues)
                        throw new Exception("Eşlikçisiz örnek, işitsel karşılaştırmanın sınırını kaydırdı");
                    compared++;
                }
                for(int j=0;j<24;j++)known.Score(channel,true);
                if(known.Trials[channel]==order.Length+24&&known.OtherCue[channel]==0&&
                    known.WithCue(channel,sign,.6)==.6)expired++;
            }
            Check(compared==448,"448 yerleşimde eşlikçisi bilinmeyen örnekler ikinci sözcüğün kanıtını artırmıyor veya gizlemiyor");
            Check(expired==16,"Tek sözcüklü yeni çiftler geçmişi yaşlandırıyor, süresi dolan bağlam geri gelmiyor");

            var b=Fresh();PairSeries(b,22);var seed=b.Seed;var action=b.Action;
            var intent=b.Mind.Intention;var target=b.Target;
            var bank=Enumerable.Range(0,15).Select(k=>
                Enumerable.Range(0,4).Select(c=>PairStimuli(k,c)).ToArray()).ToArray();
            for(int k=0;k<24;k++){
                bool weak=k==13||k==17||k==21||k==23;
                FieldTrial(b,NovelComparison(k,weak?2:k<12&&k%2==1?3:1),k<12?"a":weak?"acac":"ad");
                for(int row=0;row<2;row++)for(int c=0;c<4;c++)
                    FieldTrial(b,bank[(2*k+row)%15][c],((c&1)==1?"a":"b")+((c&2)==2?"c":"d")+"z");
            }
            var evidence=Learned(b,'a').PairLink.Transfer;
            double plain=PairCue(b,"a",0),limited=PairCue(b,"ac",0);
            var store=new Store(dir);store.Save(b);var copy=Store.Read(store.FileName);
            Check(evidence.Trials[1]==24&&evidence.Correct[1]==20&&evidence.OtherCue[1]>>24==0&&
                plain>.4&&limited>0&&limited<plain*.2&&Near(plain,PairCue(b,"ad",0))&&
                Near(limited,PairCue(copy,"ca",0))&&Near(PairCue(b,"ac",1),PairCue(b,"c",1)),
                "İlk 12 çiftte tek sözcük duyulması sonraki iki sözcüklü aktarımı maskelemiyor, kayıt sonucu koruyor");
            FieldTrial(b,NovelComparison(24,3),"ac");
            Check(evidence.Trials[1]==25&&PairCue(b,"a",0)>.2&&Near(PairCue(b,"ac",0),PairCue(b,"a",0))&&
                seed==b.Seed&&action==b.Action&&intent==b.Mind.Intention&&target==b.Target&&b.VocalMotif==0&&
                b.Mind.Language.Valid(b.ObservationTime),
                "Yeni çiftte doğru tahmin bağlam kısıtını kaldırıyor, seçimler ve seslenme değişmiyor");
        }

        static void CompanionTimingChecks(string dir){
            var original=Fresh();PairSeries(original,22);
            var baseline=new Store(dir);baseline.Save(original);
            int outside=0,ambiguous=0,excluded=0,unchanged=0;
            // Each run starts with the same four predictions. A conflicting
            // third word either precedes the pair or can overlap its view.
            for(int cell=0;cell<4;cell++)for(int axis=0;axis<2;axis++){
                int hue=cell&1,shape=2+(cell>>1);
                char x="badc"[hue],y="badc"[shape],third="badc"[(axis==0?hue:shape)^1];
                foreach(string mode in new[]{"before","edge","inside","unknown","again","oldGap","gap","repeat"}){
                    var b=Store.Read(baseline.FileName);var scene=b.Attention.Language;
                    var action=b.Action;var seed=b.Seed;var target=b.Target;var intent=b.Mind.Intention;
                    double at=b.ObservationTime+24;
                    PresentField(b,NovelComparison(0,cell),at-1.25);
                    var item=scene.Begin(b,"t",clock:new WordClock(at,0,0,1.5));
                    double end=mode=="edge"?.25:mode=="inside"?.32:mode=="unknown"?double.NaN:.25-1.0/Acoustics.Rate;
                    var words=new System.Collections.Generic.List<HeardWord>{TimedSymbol(third,.01,end)};
                    if(mode=="again")words.Add(TimedSymbol(third,.31,.47));
                    if(mode=="gap"||mode=="oldGap")words.Add(PartialMention(mode=="gap"?.32:.14));
                    words.Add(TimedSymbol(x,.54,.81));words.Add(TimedSymbol(y,.86,1.10));
                    if(mode=="repeat")words.Add(TimedSymbol(x,1.18,1.35));
                    if(axis==1)words.Reverse();
                    scene.Recognized(b,item,words);
                    var prediction=item.PairExpectation;
                    double first=prediction.Read(0),second=prediction.Read(1);
                    At(b,at+9);scene.Tick(b);CameraView(b,new RoomItem[0]);
                    var a=Learned(b,x).PairLink.Transfer;var d=Learned(b,y).PairLink.Transfer;
                    int ax=a.OtherCue==null?0:(int)a.OtherCue[hue];
                    int ay=d.OtherCue==null?0:(int)d.OtherCue[shape];
                    if(mode=="before"||mode=="oldGap"||mode=="repeat"){
                        if(ax==shape-1&&ay==hue+1)outside++;
                        if(Learned(b,third).PairLink.Transfer==null&&a.Trials[hue]==1&&d.Trials[shape]==1)excluded++;
                    }else if(ax==0&&ay==0)ambiguous++;
                    if(prediction.Read(0)==first&&prediction.Read(1)==second&&a.Correct[hue]==1&&d.Correct[shape]==1&&
                        b.Mind.Language.Valid(b.ObservationTime)&&seed==b.Seed&&target==b.Target&&action==b.Action&&
                        intent==b.Mind.Intention&&b.VocalMotif==0)unchanged++;
                }
            }
            Check(outside==24,"Görüntüden bir ses örneği önce biten rakip sözcük iki görsel ilişkinin işitsel bağlamını gizlemiyor");
            Check(ambiguous==40,"Sınırdaki, örtüşen, belirsiz veya yeniden duyulan rakip ve eksik ses bağlam kanıtını engelliyor");
            Check(excluded==24,"Erken sözcük çifte katılmıyor, aynı görüşteki tekrar ek puan almıyor");
            Check(unchanged==64,"64 zamanlamada önceden yapılan tahmin, tekil sonuçlar ve karar durumu korunuyor");
        }

        static void InterruptedCompanionChecks(string dir){
            var original=Fresh();PairSeries(original,22);
            var store=new Store(dir);store.Save(original);
            int split=0,shared=0,single=0,unchanged=0;
            for(int cell=0;cell<4;cell++)foreach(bool delayed in new[]{false,true})
            foreach(string mode in new[]{"apart","clear","repeat","stale","before","edge","core","both"}){
                var b=Store.Read(store.FileName);var scene=b.Attention.Language;var memory=b.Mind.Language;
                int hue=cell&1,shape=2+(cell>>1);
                char x="badc"[hue],y="badc"[shape];
                var pair=NovelComparison(0,cell);
                double start=b.ObservationTime+24+.375*SampleTime,lag=delayed?.125:0;
                var unknown=new[]{new System.Drawing.Rectangle(8,203,10,10)};
                var broken=delayed?pair.Select(p=>p.WithUnresolvedField(unknown)).ToArray():
                    pair.Concat(new[]{Cutout(61,1,1)}).ToArray();
                Action<double,RoomItem[]> see=(t,p)=>{At(b,start+t+lag);CameraView(b,p,lag);};
                see(0,pair);see(1,pair);see(2,mode=="clear"?pair:broken);see(3,pair);see(4,pair);
                At(b,start+4.5);
                var item=scene.Begin(b,"t",clock:new WordClock(start+4.5,delayed?640:0,delayed?.46:.5,5));
                var words=new System.Collections.Generic.List<HeardWord>{
                    TimedSymbol(x,1.2,1.56),TimedSymbol(y,4.4,4.7)};
                // A repetition may complete the shared observation on
                // either side. An ineligible earlier occurrence cannot.
                if(mode=="repeat"||mode=="stale")words.Add(TimedSymbol(y,1.8,2.1));
                if(mode=="stale")Learned(b,y).LastEvidence=start-8.5;
                if(mode=="before"||mode=="edge"||mode=="core"){
                    var token=TimedSymbol(x,3.7,mode=="before"?4-SampleTime:mode=="edge"?4:4.05);
                    if(mode=="core")token.CoreEndSample=4*Acoustics.Rate-1;
                    words.Add(token);
                }
                if(mode=="both"){
                    words.Add(TimedSymbol(x,4.05,4.25));words.Add(TimedSymbol(y,1.8,2.1));
                }
                if(delayed){words.Reverse();At(b,start+12);}
                var seed=b.Seed;var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
                long clock=memory.Pairs.Clock;
                scene.Recognized(b,item,words);
                var prediction=item.PairExpectation;
                double colour=prediction.Read(0),form=prediction.Read(1);
                At(b,start+13);scene.Tick(b);
                var a=Learned(b,x).PairLink.Transfer;var d=Learned(b,y).PairLink.Transfer;
                int ax=a.OtherCue==null?0:(int)a.OtherCue[hue];
                int ay=d.OtherCue==null?0:(int)d.OtherCue[shape];
                if(item.Comparison.Views.Length!=(mode=="clear"?1:2))throw new Exception("Görüş aralığı kurulamadı");
                if(mode=="clear"||mode=="repeat"||mode=="edge"||mode=="both"){
                    if(ax==shape-1&&ay==hue+1)shared++;
                }else if(ax==0&&ay==0)split++;
                if(a.Trials[hue]==1&&a.Correct[hue]==1&&d.Trials[shape]==1&&d.Correct[shape]==1&&
                    memory.Pairs.Clock==clock+1&&memory.Valid(b.ObservationTime))single++;
                if(prediction.Read(0)==colour&&prediction.Read(1)==form&&seed==b.Seed&&action==b.Action&&
                    goal==b.Target&&intent==b.Mind.Intention&&b.VocalMotif==0)unchanged++;
            }
            Check(split==32,"32 kesintide ayrı görüşlerde kalan sözcükler birbirinin aktarım güvenini değiştirmiyor");
            Check(shared==32,"32 ortak görüşte geçerli tekrar ve yeniden görünme sınırı iki yönde de korunuyor");
            Check(single==64,"64 dizide tekil renk ve biçim tahminleri aynı nesne çifti için yalnız birer kez ölçülüyor");
            Check(unchanged==64,"Görüş aralıkları çözülürken önceki tahmin ve karar durumu değişmiyor");
        }

        static void LocalCompanionChecks(string dir){
            var original=Fresh();PairSeries(original,22);
            var store=new Store(dir);store.Save(original);
            int separate=0,ambiguous=0,individual=0,gaps=0;
            for(int cell=0;cell<4;cell++)foreach(bool reverse in new[]{false,true})
            foreach(string mode in new[]{"isolated","conflict","stale","exit","overlap","local","gap","cross","uncertain","both"}){
                var b=Store.Read(store.FileName);var scene=b.Attention.Language;var memory=b.Mind.Language;
                int hue=cell&1,shape=2+(cell>>1),opposite=(reverse?hue:shape)^1;
                char x="badc"[hue],y="badc"[shape],z="badc"[opposite],mate=reverse?y:x;
                var pair=NovelComparison(0,cell);
                double start=b.ObservationTime+24+.375*SampleTime;
                long clock=memory.Pairs.Clock;
                // In clip time the two clear intervals are [1,3) and [4,5].
                for(int k=0;k<5;k++){
                    At(b,start+k);CameraView(b,k==2?pair.Concat(new[]{Cutout(61,1,1)}).ToArray():pair);
                }
                At(b,start+4.5);
                var item=scene.Begin(b,"t",clock:new WordClock(start+4.5,0,.5,5));
                var words=new System.Collections.Generic.List<HeardWord>{
                    TimedSymbol(x,4.1,4.32),TimedSymbol(y,4.4,4.7)};
                bool gap=mode=="gap"||mode=="cross"||mode=="uncertain"||mode=="both";
                if(gap){
                    words[0].OmittedStartSamples=new[]{Acoustics.Rate};
                    words[0].OmittedEnds=new[]{mode=="uncertain"?double.NaN:mode=="cross"?4:1.75};
                    if(mode=="both"){
                        words.Add(TimedSymbol(x,1.8,2.1));words.Add(TimedSymbol(y,2.3,2.6));
                    }
                }else if(mode=="exit"||mode=="overlap"){
                    words[0]=TimedSymbol(x,1.2,1.4);words[1]=TimedSymbol(y,1.8,2.1);
                    words.Add(TimedSymbol(z,mode=="exit"?3:3-SampleTime,4.5));
                }else{
                    words.Add(mode=="local"?TimedSymbol(z,4.8,4.9):TimedSymbol(z,1.14,1.37));
                    if(mode=="conflict"||mode=="stale")words.Add(TimedSymbol(mate,1.6,2.1));
                    if(mode=="stale")Learned(b,mate).LastEvidence=start-8.5;
                }
                if(reverse)words.Reverse();
                var seed=b.Seed;var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
                scene.Recognized(b,item,words);
                At(b,start+13);scene.Tick(b);
                var a=Learned(b,x).PairLink.Transfer;var d=Learned(b,y).PairLink.Transfer;
                var third=Learned(b,z).PairLink.Transfer;
                int ax=a.OtherCue==null?0:(int)a.OtherCue[hue],ay=d.OtherCue==null?0:(int)d.OtherCue[shape];
                if(mode=="isolated"||mode=="exit"||mode=="stale"||mode=="gap"||mode=="both"){
                    if(ax==shape-1&&ay==hue+1)separate++;
                }else if(ax==0&&ay==0)ambiguous++;
                if(gap&&memory.Pairs.Gaps[cell]==1&&Learned(b,x).PairLink.Cells[cell].Accounted==1&&
                   Learned(b,y).PairLink.Cells[cell].Accounted==1)gaps++;
                if(a.Trials[hue]==1&&d.Trials[shape]==1&&a.Correct[hue]==1&&d.Correct[shape]==1&&
                   (gap?third==null:third!=null&&third.Trials[opposite]==1&&third.Correct[opposite]==0&&third.OtherCue==null)&&
                   memory.Pairs.Clock==clock+1&&memory.Valid(b.ObservationTime)&&seed==b.Seed&&goal==b.Target&&
                   action==b.Action&&intent==b.Mind.Intention&&b.VocalMotif==0)individual++;
            }
            Check(separate==40,"Ayrı görüşteki rakip, eksik ses veya eski tekrar doğrulanan sözcük çiftini gölgelemiyor");
            Check(ambiguous==40,"Ortak görüşte çakışma, bilinmeyen boşluk veya iki farklı tam eşleşme bağlam oluşturmuyor");
            Check(gaps==32,"Başka aralıkta eşleşme bulunsa da eksik sözcük olasılığı karşılaştırma kaydında korunuyor");
            Check(individual==80,"80 kesintide her sözcük ayrı puanlanıyor, karşılaşma bir kez sayılıyor ve kararlar değişmiyor");
        }

        static void PairCalibrationChecks(string dir){
            LocalCompanionChecks(System.IO.Path.Combine(dir,"yerel-eslikci"));
            InterruptedCompanionChecks(System.IO.Path.Combine(dir,"kesintili-eslikci"));
            CompanionTimingChecks(System.IO.Path.Combine(dir,"eslikci-zamani"));
            CompanionCoverageChecks(System.IO.Path.Combine(dir,"kapsam"));
            CompanionIntervalChecks(System.IO.Path.Combine(dir,"donem"));
            CompanionPairChecks(System.IO.Path.Combine(dir,"eslikci"));
            ChangingPairChecks();
            var bank=Enumerable.Range(0,15).Select(k=>
                Enumerable.Range(0,4).Select(c=>PairStimuli(k,c)).ToArray()).ToArray();
            var bird=Fresh();PairSeries(bird,25);
            var seed=bird.Seed;var action=bird.Action;var intent=bird.Mind.Intention;
            var learned=Learned(bird,'a').PairLink;
            Action<int> familiar=k=>{
                for(int r=0;r<2;r++)for(int c=0;c<4;c++)
                    FieldTrial(bird,bank[(2*k+r)%15][c],((c&1)==1?"a":"b")+((c&2)==2?"c":"d")+"z");
            };
            double total=0;
            for(int k=0;k<48;k++){
                if(k>=30)total+=PairCue(bird,"a",0);
                var pair=NovelComparison(k,k%2);
                if(k%3==0)Array.Reverse(pair);
                FieldTrial(bird,pair,k%2==0?"adad":"ad",k%2==0);
                familiar(k);
            }
            var evidence=learned.Transfer;
            Check(evidence.Trials[1]==48&&evidence.Correct[1]==24&&total/18<.1&&
                learned.Candidate(bird.Mind.Language.Pairs,0)>.5,
                "Tanıdık sahnelerde güçlü kalan renk ilişkisi, yeni çiftlerde yarı yarıya yanılınca zayıflıyor");
            Check(PairCue(bird,"d",1)<-.65&&Learned(bird,'d').PairLink.Transfer.Correct[2]==48&&
                evidence.Trials.Sum()==48&&evidence.Reliability(0)==1,
                "Aynı karşılaşmada doğru kalan dış hat farkı korunuyor, karşıt yöne kanıt yazılmıyor");
            for(int k=0;k<15;k++)familiar(k);
            double weak=PairCue(bird,"a",0);
            Check(evidence.Trials[1]==48&&weak<.1,
                "Tanıdık çiftleri 120 kez yeniden görmek aktarım açığını kapatmıyor");
            var store=new Store(dir);store.Save(bird);var copy=Store.Read(store.FileName);
            Check(Near(PairCue(copy,"a",0),weak)&&Near(PairCue(copy,"d",1),PairCue(bird,"d",1)),
                "Kaydı yeniden okumak ilk karşılaşmalardaki belirsizliği koruyor");
            PairOrderChecks(store.FileName,bird,copy);
            for(int k=48;k<76;k++){
                FieldTrial(bird,NovelComparison(k,1),"ad");familiar(k);
            }
            Check(evidence.Trials[1]==76&&PairCue(bird,"a",0)>.75,
                "Daha önce belirsiz kalan ilişki başka çiftlerde tekrar tekrar doğrulanınca toparlanıyor");
            FieldTrial(bird,NovelComparison(76,0),"ad");familiar(76);
            Check(PairCue(bird,"a",0)>.45,
                "Tek karşı örnek birikmiş aktarım kanıtını ortadan kaldırmıyor");
            for(int k=77;k<95;k++){
                FieldTrial(bird,NovelComparison(k,0),"ad");familiar(k);
            }
            Check(evidence.Trials[1]==95&&PairCue(bird,"a",0)==0&&PairCue(bird,"d",1)<-.65,
                "Sürekli bozulan renk beklentisi yön değiştirmeden sönüyor, doğru biçim bağı korunuyor");
            Check(seed==bird.Seed&&action==bird.Action&&intent==bird.Mind.Intention&&bird.VocalMotif==0,
                "Aktarım güveni hareket, ses, niyet veya rastgele sayı seçmiyor");
        }
    }
}
