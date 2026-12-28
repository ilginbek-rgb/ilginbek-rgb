using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        static void LocalContextChecks(string dir){
            var x=Symbol('x');var y=Symbol('y');
            var b=Fresh();var m=b.Mind.Language;var pool=m.ReceptivePool;
            int seed=b.Seed;var a=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
            var cues=new double[LanguageMemory.Dimensions];
            for(int i=0;i<96;i++){
                bool first=i%2==0,hasWord=first==(i/2%2==0);
                At(b,100+17*i);
                cues[2]=first?1:0;cues[3]=hasWord?1:0;
                cues[4]=i%8<4?.75:0;cues[29]=hasWord?1:0;
                var speech=hasWord?new[]{x,x}:new[]{y};
                for(int rep=0;rep<4;rep++)
                    m.Learn(b,speech,cues,b.Time,"r",null,null,null,ReceptiveMemory.Screen|ReceptiveMemory.Camera);
            }
            var u=m.Lookup(x.Key).Receptive;
            var local=u.Links.Single(l=>l.Cue==3).Local;
            var stable=u.Links.Single(l=>l.Cue==4).Local;
            Check(local.First.Count+local.Second.Count==47&&local.Contrast>.9&&
                Near(local.Contrast,u.Links.Single(l=>l.Cue==29).Local.Contrast)&&pool.Windows.All(n=>n==96),
                "İlk karşılaşma kendini doğrulamıyor, aynı bölüm dört kez gelse de 47 ayrı karşılaştırma kalıyor");
            Check(stable.Contrast==0&&stable.First.Both+stable.Second.Both>0&&
                u.Links.Single(l=>l.Cue==2).Local.Contrast==0,
                "İki konuşmada da görünen durum ve yalnız sıra bilgisi sözcüğe yüklenmiyor");
            Check(m.Valid(b.Time)&&b.Seed==seed&&b.Action==a&&b.Target==goal&&b.Mind.Intention==intent,
                "Yerel karşılaştırma eylem, niyet, hedef veya rastgele sayı tüketmiyor");
            var store=new Store(dir);store.Save(b);
            var copy=Store.Read(store.FileName);var cm=copy.Mind.Language;
            var restored=cm.Lookup(x.Key).Receptive.Links.Single(l=>l.Cue==3).Local;
            Check(restored.Contrast==local.Contrast&&restored.Second.Gain==local.Second.Gain&&
                restored.First.Recent==local.First.Recent&&cm.Valid(copy.Time),
                "İki sıradaki kanıt ve kısa dönem kestirimi kayıtta korunuyor");
            restored.First.WithOnly++;
            bool rejected=!cm.Valid(copy.Time);restored.First.WithOnly--;
            restored.Second.Recent=double.NaN;
            Check(rejected&&!cm.Valid(copy.Time),"Geçmişi aşan yerel eşleşme ve bozuk kısa dönem reddediliyor");
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("ReceptiveSynapse").Elements("Local").Remove();xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName).Mind.Language;
            Check(legacy.Lookup(x.Key).Receptive.Links.All(l=>l.Local==null),
                "Eski toplamlardan komşu konuşmaların sırası uydurulmuyor");

            var change=new LocalContext();
            for(int i=0;i<60;i++)change.Observe(i%2==0,true,false);
            change.Observe(true,false,true);
            double once=change.Contrast;
            for(int i=1;i<40;i++)change.Observe(i%2==0,false,true);
            Check(once>.75&&change.Contrast<-.7,"Tek aykırı eşleşme bağı silmiyor, kalıcı değişimde ters yön öğreniliyor");
            var repeated=new WordExperience();repeated.Voice.Number=-1;
            var second=new WordExperience();second.Voice.Number=-2;
            var syn=new ReceptiveSynapse{Cue=29,Hits=3};repeated.Receptive.Links.Add(syn);
            var pairs=new ContextWindow();
            Action<double,int,bool,bool,bool> add=(at,series,word,heard,unknown)=>{
                var w=new ReceptiveWindow{At=at,Session="a",Series=series};
                w.Active.Add(word?repeated:second);
                if(heard)w.Repeated.Add(repeated);
                cues[29]=word?1:0;
                pairs.Observe(w,2,cues,unknown?new HashSet<int>{29}:null);
            };
            add(10,1,true,false,false);add(10,1,false,false,false);add(22,1,false,false,false);
            add(40,2,true,false,false);add(60,2,false,false,true);
            add(80,2,true,false,false);add(100,2,false,true,false);
            add(120,2,true,false,false);add(241,2,false,false,false);
            Check(syn.Local==null,"Örtüşen, kesilen, belirsiz veya tekrarlı karşılaştırma yokluk kanıtı oluşturmuyor");
            add(260,2,true,false,false);
            Check(syn.Local!=null&&syn.Local.Second.WithOnly==1,"Kesintiden sonraki ilk uygun çift doğru yönde tek kez sayılıyor");
            MatchedContextChecks(Path.Combine(dir,"matched"));
            OrderedContextChecks(Path.Combine(dir,"ordered"));
            ContextTransferChecks(Path.Combine(dir,"transfer"));
        }

        static HeardWord[] OrderedTokens(string sentence){
            return sentence.Select((c,i)=>TimedSymbol(c,.1+.3*i,.35+.3*i)).ToArray();
        }
        static void OrderedContextChecks(string dir){
            var b=Fresh();var m=b.Mind.Language;var scene=new double[LanguageMemory.Dimensions];
            var seed=b.Seed;var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
            string key=Symbol('x').Key;
            Func<int,ReceptiveSynapse> cue=id=>m.Lookup(key).Receptive.Links.Single(l=>l.Cue==id);
            double exact=0,gap=0,gain=0;
            for(int n=-1;n<48;n++){
                if(n==18){
                    var link=cue(29);exact=link.Ordered.Pairs.Contrast;gap=link.MatchedContrast.Value-exact;
                    gain=Math.Pow(link.MatchedForecast.Value-1,2)-Math.Pow(link.OrderedForecast.Value-1,2);
                }
                for(int t=0;t<2;t++){
                    bool extra=n<0||t==n%2;
                    string words=!extra?"aab":n%3==0?"aaxb":n%3==1?"baax":"aaaxb";
                    double at=140+17*(2*n+t);At(b,at);
                    scene[3]=extra&&n%3!=0?1:0;scene[4]=!extra||n<0?1:0;scene[29]=extra?1:0;
                    m.Learn(b,OrderedTokens(words),scene,at,"r",null,sensors:ReceptiveMemory.Camera|ReceptiveMemory.Screen,
                        clock:new WordClock(at,0,0,2));
                }
                if(n==14&&cue(3).OrderedForecast.HasValue)throw new Exception("Eksik sıradan erken kanıt");
                if(n==18){
                    var narrow=cue(29).Ordered;
                    Check(narrow.Probes==1&&gap>0&&gain<0&&Near(cue(29).OrderedGain,gain)&&
                        Near(narrow.Cross,gap*(1-exact))&&Near(narrow.Spread,gap*gap),
                        "Aynı dizideki ilk sınama, iki geçmişi de mevcut çifti öğrenmeden önce karşılaştırıyor");
                }
            }
            var x=cue(3);
            Check(x.MatchedForecast>.5&&x.OrderedForecast==0&&x.Ordered.Pairs.First.Neither==8&&
                x.Ordered.Pairs.Second.Neither==8&&x.Ordered.Probes==10&&x.Matched.Probes==42,
                "Tek ek sözcükle birlikte sıra veya tekrar sayısı da değişiyorsa o fark sözcüğe yüklenmiyor");
            Check(cue(29).OrderedForecast>.8&&cue(4).OrderedForecast<-.8&&m.Valid(b.Time)&&
                m.ReceptivePool.Windows.All(count=>count==98)&&seed==b.Seed&&action==b.Action&&goal==b.Target&&intent==b.Mind.Intention,
                "Aynı sıradaki tekrarlar korunuyor, kamera ve ekran ayrı öğreniliyor, olay ve karar sayısı değişmiyor");
            var store=new Store(dir);store.Save(b);
            var copy=Store.Read(store.FileName);
            var restored=copy.Mind.Language.Lookup(key).Receptive.Links.Single(l=>l.Cue==3);
            Check(restored.OrderedForecast==0&&restored.Ordered.Probes==10&&restored.MatchedForecast==x.MatchedForecast&&
                restored.OrderedGain==x.OrderedGain&&x.OrderedGain>0,
                "Sıra kanıtı ve desteklenen sıfır fark kalıcı belleğe taşınıyor");
            restored.OrderedGain=double.NaN;
            Check(!copy.Mind.Language.Valid(copy.Time),"Geçersiz sıralı tahmin hatası kayıttan kabul edilmiyor");
            restored.OrderedGain=x.OrderedGain;
            restored.Matched=null;
            bool orphan=!copy.Mind.Language.Valid(copy.Time);
            restored.Matched=x.Matched;
            restored.Ordered.Pairs.First.Neither--;restored.Ordered.Pairs.First.WithoutOnly++;
            Check(orphan&&!copy.Mind.Language.Valid(copy.Time),"Üst kümesi eksik veya çelişkili sıralı karşılaştırma reddediliyor");
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("ReceptiveSynapse").Elements("Ordered").Remove();
            xml.Descendants("ReceptiveSynapse").Attributes("OrderedGain").Remove();xml.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Language.Lookup(key).Receptive.Links.Single(l=>l.Cue==3);
            Check(old.OrderedForecast==null&&old.MatchedForecast==x.MatchedForecast&&!xml.Descendants("Sequence").Any(),
                "Sözcük dizisi kaydedilmiyor ve eski sayımlardan sıralı çift üretilmiyor");
            OrderedBoundaries();
        }
        static void OrderedBoundaries(){
            int paths=0;
            foreach(string cause in new[]{"valid","missing","clip","overlap","back","truncated","repeated","untimed","rejected"}){
                var b=Fresh();var memory=b.Mind.Language;
                var scene=new double[LanguageMemory.Dimensions];scene[3]=1;
                for(int i=0;i<4;i++){
                    double at=120+18*i;At(b,at);
                    var tokens=OrderedTokens(i==3?"ab":i==2&&cause=="repeated"?"axxb":"axb");
                    if(i==2){
                        if(cause=="missing")tokens[1].Start=double.NaN;
                        if(cause=="clip")tokens[2].End=1.6;
                        if(cause=="overlap")tokens[1].Start=tokens[0].End-1.0/Acoustics.Rate;
                        if(cause=="back")Array.Reverse(tokens);
                        if(cause=="truncated")tokens[1].CoreEndSample=4000;
                        if(cause=="rejected")tokens[0].OmittedEnds=new[]{double.NaN};
                    }
                    memory.Learn(b,tokens,scene,at,"a",null,clock:i==3&&cause=="untimed"?(WordClock?)null:new WordClock(at,0,0,1.5));
                }
                var link=memory.Lookup(Symbol('x').Key).Receptive.Links.Single(l=>l.Cue==3);
                if(link.Local.First.Both!=1||
                    (cause=="rejected"?link.Matched!=null:link.Matched.Pairs.First.Both!=1)||
                    (link.Ordered!=null)!=(cause=="valid"))
                    throw new Exception("Sıra sınırı · "+cause);
                paths++;
            }
            var rows=new[]{new TurkishDecoder.Row{start=.1,end=.35,word="ilk",conf=.95},
                new TurkishDecoder.Row{start=.4,end=.65,word="ara",conf=.4},
                new TurkishDecoder.Row{start=.7,end=.95,word="son",conf=.96}};
            var kept=new List<HeardWord>();var audio=TimingTone(1500,Acoustics.Rate);
            TurkishDecoder.ExtractWords(rows,audio,"t",kept,null);
            bool omitted=kept.Count==2&&kept.All(t=>t.IncompleteSequence);
            kept.Clear();rows[1].conf=.96;
            TurkishDecoder.ExtractWords(rows,audio,"t",kept,null);
            Check(paths==9&&omitted&&kept.Count==3&&kept.All(t=>!t.IncompleteSequence),
                "Güvensiz ara söz, zaman belirsizliği, örtüşme ve çift ekleme sıra kanıtı üretmiyor");
        }

        static void MatchedContextChecks(string dir){
            var x=Symbol('x');var y=Symbol('y');var z=Symbol('z');
            var b=Fresh();var m=b.Mind.Language;
            int seed=b.Seed;var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
            var cues=new double[LanguageMemory.Dimensions];
            double prior=0,delta=0;
            // Most pairs change X and Y together. On the remaining pairs
            // either X or Y varies alone. Only X predicts the cue.
            for(int i=0;i<200;i++){
                int pair=i/2,kind=pair%10;
                bool extra=(i%2==0)==(pair%2==0);
                bool withX=extra||kind>=8,withY=extra&&(kind<6||kind>=8);
                var speech=withY?new[]{y,z,x,y}:withX?new[]{x,z}:new[]{z};
                At(b,100+17*i);
                cues[3]=cues[29]=withX?1:0;
                cues[4]=!withX||pair==0?1:0;
                m.Learn(b,speech,cues,b.Time,"r",null,null,null,ReceptiveMemory.Screen|ReceptiveMemory.Camera);
                if(i==71){
                    var link=m.Lookup(x.Key).Receptive.Links.Single(l=>l.Cue==3);
                    prior=link.MatchedContrast.Value;
                    delta=link.Local.Contrast-prior;
                }
                if(i==73){
                    var prediction=m.Lookup(x.Key).Receptive.Links.Single(l=>l.Cue==3).Matched;
                    Check(prediction.Probes==1&&delta>0&&Near(prediction.Spread,delta*delta)&&
                        Near(prediction.Cross,delta*(1-prior)),
                        "İlk karşılaştırma iki geçmişi de güncellemeden önceki tahminlerle puanlanıyor");
                }
                if(i==11||i==13){
                    var link=m.Lookup(x.Key).Receptive.Links.Single(l=>l.Cue==3);
                    Check(link.MatchedContrast==null&&link.MatchedForecast==null&&
                        (i==11?link.Matched==null:link.Matched.Pairs.First.Count==1),
                        i==11?"Birlikte değişen iki sözden tek birine kanıt yazılmıyor":
                        "Tek sıradaki kanıt sıfır etki olarak yorumlanmıyor");
                }
            }
            var links=m.Lookup(x.Key).Receptive.Links;
            var main=links.Single(l=>l.Cue==3);
            var companion=m.Lookup(y.Key).Receptive.Links.Single(l=>l.Cue==3);
            Check(main.Matched.Pairs.First.WithOnly==10&&main.Matched.Pairs.Second.WithOnly==10&&
                main.MatchedContrast>.8&&links.Single(l=>l.Cue==29).MatchedContrast==main.MatchedContrast&&
                links.Single(l=>l.Cue==4).MatchedContrast<-.8,
                "Öteki sözcükler sabitken olay, kamera ve ekranda artış ve azalış ayrı öğreniliyor");
            Check(companion.Local.Contrast>.6&&companion.MatchedContrast==0&&
                companion.Matched.Pairs.First.Both==10&&companion.Matched.Pairs.Second.Both==10&&
                companion.MatchedForecast==0&&companion.Matched.Probes==14&&companion.Matched.Spread>0,
                "Sık eşlik eden sözün genel bağı güçlü olsa da tek başına eklenmesi fark öngörmüyor");
            Check(main.MatchedForecast>main.MatchedContrast&&main.MatchedForecast<main.Local.Contrast&&
                main.Matched.Probes==14&&main.Matched.Cross>0,
                "Önceki eşlenmiş çiftlerde yararlı olan genel bağ yeni tahmine katkı veriyor");
            Check(m.Valid(b.Time)&&m.ReceptivePool.Windows.All(n=>n==200)&&
                b.Seed==seed&&b.Action==action&&b.Target==goal&&b.Mind.Intention==intent,
                "Eşlenmiş alt küme ek deneyim, motor komut veya rastgele sayı üretmiyor");
            var store=new Store(dir);store.Save(b);
            var copy=Store.Read(store.FileName);var cm=copy.Mind.Language;
            var restored=cm.Lookup(x.Key).Receptive.Links.Single(l=>l.Cue==3);
            Check(restored.MatchedContrast==main.MatchedContrast&&restored.MatchedForecast==main.MatchedForecast&&
                restored.Matched.Pairs.Second.Gain==main.Matched.Pairs.Second.Gain&&
                cm.Lookup(y.Key).Receptive.Links.Single(l=>l.Cue==3).MatchedContrast==0&&cm.Valid(copy.Time),
                "Öteki sözler sabitken ölçülen fark ve sıfır tahmini kayıtta ayrı korunuyor");
            var all=restored.Local;restored.Local=null;
            bool orphan=!cm.Valid(copy.Time);restored.Local=all;
            var history=restored.Matched;
            history.Probes++;
            bool excess=!cm.Valid(copy.Time);history.Probes--;
            double cross=history.Cross;history.Cross=100;
            Check(excess&&!cm.Valid(copy.Time),"Fazladan deneme ve olanaksız tahmin katkısı reddediliyor");
            history.Cross=cross;
            // Preserve aggregate hits but move a matched count to an
            // outcome absent from the corresponding local direction.
            history.Pairs.First.WithOnly--;history.Pairs.First.Both++;
            Check(orphan&&!history.Pairs.SubsetOf(all)&&!cm.Valid(copy.Time),
                "Genel geçmişi olmayan veya onunla çelişen eşlenmiş çiftler reddediliyor");
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("ReceptiveSynapse").Elements("Matched").Remove();xml.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Language.Lookup(x.Key).Receptive.Links.Single(l=>l.Cue==3);
            Check(old.Matched==null&&old.MatchedContrast==null&&old.Local.Contrast==main.Local.Contrast,
                "Eski kayıttaki genel eşleşmeden sözcüklerin tek başına katkısı uydurulmuyor");

            var a=new WordExperience();a.Voice.Number=-1;
            var c=new WordExperience();c.Voice.Number=-2;
            var other=new WordExperience();other.Voice.Number=-23;
            var syn=new ReceptiveSynapse{Cue=29,Hits=3};a.Receptive.Links.Add(syn);
            var pairs=new ContextWindow();
            Action<int,bool,WordExperience,WordExperience,bool> sample=(i,active,shared,repeat,unknown)=>{
                var w=new ReceptiveWindow{At=10+17*i,Session="a",Series=1};
                w.Active.Add(shared);
                if(active)w.Active.Add(a);
                if(repeat!=null)w.Repeated.Add(repeat);
                cues[29]=active?1:0;
                pairs.Observe(w,2,cues,unknown?new HashSet<int>{29}:null);
            };
            sample(0,true,c,null,false);sample(1,false,other,null,false);
            sample(2,true,c,null,false);sample(3,false,c,a,false);
            sample(4,false,c,null,true);sample(5,true,c,null,false);
            sample(6,true,c,null,false);sample(7,false,c,null,true);
            sample(8,false,c,a,false);sample(9,false,c,null,false);
            sample(10,true,c,null,false);sample(11,false,c,other,false);
            Check(ReceptiveCompany.Tag(other.Voice.Number)==ReceptiveCompany.Tag(c.Voice.Number)&&
                syn.Local.First.WithOnly==2&&syn.Matched==null,
                "Çakışan özetler, tekrar edilen ek söz ve iki yönde de belirsiz kamera yokluğu eşlenmiyor");
            sample(12,false,c,null,false);sample(13,true,c,null,false);
            Check(syn.Matched.Pairs.Second.WithOnly==1&&syn.Matched.Pairs.First.Count==0,
                "Belirsiz çiftlerden sonra ilk eksiksiz çift bir kez ölçülüyor");
            MatchedTransferChecks();
        }

        static void MatchedTransferChecks(){
            var cues=new double[LanguageMemory.Dimensions];
            var baseline=new double[2];var estimate=new double[2];var count=new int[2];
            var adapted=new double[2];
            for(int run=0;run<512;run++){
                var r=new Random(410099+run*3191);
                var pool=new ReceptiveMemory();
                var words=Enumerable.Range(1,5).Select(i=>new WordExperience{Voice=new Motif{Number=-i}}).ToArray();
                // X and Y change together on 60% of training pairs. After
                // training, substitute a new shared companion for each test.
                for(int p=0;p<122;p++){
                    int kind=p<120?r.Next(10):p==120?6:8;
                    bool first=r.Next(2)==0;
                    int common=p<120?2:3+(p-120);
                    int added=kind<8?0:1;
                    var link=p<120?null:words[added].Receptive.Links.Single(l=>l.Cue==29);
                    double broad=link==null?0:link.Local.Contrast;
                    double? matched=link==null?null:link.MatchedContrast;
                    double? prediction=link==null?null:link.MatchedForecast;
                    double outcome=0;
                    for(int t=0;t<2;t++){
                        bool extra=(t==0)==first,x=extra||kind>=8,y=extra&&(kind<6||kind>=8);
                        var w=new ReceptiveWindow{At=10+(p*2+t)*17,Session="r"};
                        w.Active.Add(words[common]);
                        if(x)w.Active.Add(words[0]);
                        if(y)w.Active.Add(words[1]);
                        cues[29]=r.NextDouble()<(x ? .90 : .10)?1:0;
                        outcome+=extra?cues[29]:-cues[29];
                        pool.Observe(w,cues,ReceptiveMemory.Events|ReceptiveMemory.Camera);
                    }
                    if(!matched.HasValue)continue;
                    count[added]++;
                    adapted[added]+=Math.Pow(prediction.Value-outcome,2);
                    baseline[added]+=Math.Pow(broad-outcome,2);
                    estimate[added]+=Math.Pow(matched.Value-outcome,2);
                }
            }
            Check(count.All(n=>n==512)&&estimate[1]<.5*baseline[1]&&adapted[1]<.5*baseline[1]&&
                adapted[0]<estimate[0]&&adapted[0]+adapted[1]<baseline[0]+baseline[1],
                "Yeni eşlikçiyle ilk tahminde yanıltıcı sözün hatası azalıyor, genel geçmiş yararlı olduğunda korunuyor");
        }
    }
}
