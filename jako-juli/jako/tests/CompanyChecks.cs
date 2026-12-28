using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird CompanySequence(string kind){
            var b=Fresh();
            for(int i=0;i<256;i++){
                int k=i%8;bool hit=k<4,x=k<3||k==4;
                bool z=kind=="split"?(k<2||k==3||k==5):
                    kind=="once"?(i==2?false:i==3?true:x):kind=="negative"&&!hit?k==5:x;
                var words=new List<char>{x?'x':'u',z?'z':'v'};
                if(kind=="filler"||kind=="alternating")words.Add(i/8%2==0?'r':'s');
                if(x&&(kind=="alternating"||kind=="alone"))words.Remove('z');
                if(i%2==0)words.Reverse();
                words.Add(words[0]);
                MixedSample(b,100+i*20,hit,words.ToArray());
            }
            return b;
        }
        static void CompanyChecks(string dir){
            double weight=0,forecast=0,gain=0;
            string[] kinds={"together","split","once","filler","negative","alternating","alone"};
            int[] expected={0,32,1,0,0,48,96};
            for(int i=0;i<kinds.Length;i++){
                var b=CompanySequence(kinds[i]);var m=b.Mind.Language;var pool=m.ReceptivePool;
                var x=MixedWord(b,'x').Receptive;var l=MixedLink(x);var c=l.Company;
                if(i==0){weight=l.Weight(pool,x);forecast=l.Forecast(pool,x);gain=l.Advantage;}
                if(!m.Valid(b.Time)||l.Hits!=96||x.Trials[2]!=128||c.Measured!=96||
                    c.MinimumOmissions()!=expected[i]||c.Alone!=(kinds[i]=="alone"?96:0)||
                    !Near(l.Weight(pool,x),weight)||!Near(l.Forecast(pool,x),forecast)||l.Advantage!=gain)
                    throw new Exception("Eşlikçi düzeni "+kinds[i]);
            }
            Check(true,"Aynı 96/128 eşleşmede sürekli eşlikçi, tek istisna ve farklı bağlamlar ayrılıyor, tahmin aynı kalıyor");
            CompanyCollisionChecks();
            IncompleteContextChecks();
            CompanyStorageChecks(dir);
            EnsembleChecks(Path.Combine(dir,"ortak-tahmin"));
            ResolvedVoteChecks(Path.Combine(dir,"net-goruntu"));
        }

        static void IncompleteContextChecks(){
            int count=0;
            foreach(bool clocked in new[]{true,false})
            foreach(bool earlier in new[]{true,false})
            for(int mask=0;mask<4;mask++){
                var b=Fresh();var m=b.Mind.Language;
                var seed=b.Seed;var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
                var scene=new double[LanguageMemory.Dimensions];
                scene[3]=scene[4]=scene[TrendCue]=1;
                // Establish the link before the pair. Then omit a token
                // alongside X, in its control window, in both, or neither.
                for(int i=0;i<6;i++){
                    double at=100+i*20;At(b,at);
                    bool x=i<2||i==2&&earlier||i==3&&!earlier||i==5;
                    var words=OrderedTokens(x?"ax":"a");
                    if((i==2||i==3)&&(mask&(x?1:2))!=0)words[0].OmittedEnds=new[]{double.NaN};
                    var w=m.Learn(b,words,scene,at,"a",null,sensors:ReceptiveMemory.Screen,
                        clock:clocked?new WordClock(at,0,0,1.5):(WordClock?)null);
                    // Camera evidence arrives separately from the other cues.
                    m.ReceptivePool.Observe(w,scene,ReceptiveMemory.Camera);
                    if(i!=3&&i!=5)continue;
                    foreach(int cue in new[]{3,4,TrendCue}){
                        var link=CompanyCue(b,'x',cue);var a=CompanyCue(b,'a',cue);
                        int extra=i==5?1:0;
                        int local=(mask&2)==0?1:0,matched=mask==0?1:0;
                        if(link.Hits!=3+extra||link.Company.Measured!=link.Hits-(mask&1)||
                            a.Hits!=i+1||a.Company.Alone!=1+extra-(mask>>1)||
                            (link.Local==null?0:link.Local.First.Both)!=(earlier?local:0)||
                            (link.Local==null?0:link.Local.Second.Both)!=(earlier?0:local)+extra||
                            (link.Matched==null?0:link.Matched.Pairs.First.Count+link.Matched.Pairs.Second.Count)!=matched+extra||
                            (link.Ordered==null?0:link.Ordered.Pairs.First.Count+link.Ordered.Pairs.Second.Count)!=(clocked?matched+extra:0))
                            throw new Exception("Eksik ses bağlamı "+cue+" / "+mask+" / "+i);
                        count++;
                    }
                }
                if(!m.Valid(b.ObservationTime)||seed!=b.Seed||action!=b.Action||goal!=b.Target||intent!=b.Mind.Intention)
                    throw new Exception("Eksik ses bağlamı kararları değiştirdi");
            }
            Check(count==96,"96 bağlamda eksik kesit sözcük yokluğu veya tek başına duyulma kanıtı vermiyor, sonraki temiz çift ölçülüyor");
        }

        static double? ClearVote(Bird b,char word,int cue=TrendCue){
            return CompanyCue(b,word,cue).ComparisonForecast(b.Mind.Language.ReceptivePool,MixedWord(b,word).Receptive);
        }
        static void ResolvedVoteChecks(string dir){
            var single=GainSequence("one",true);var empty=GainSequence("empty",false);
            var pair=GainSequence("pair",true);var gap=GainSequence("gap",false);
            Check(ClearVote(single,'x')==ClearVote(gap,'x')&&ClearVote(single,'x')>ClearVote(empty,'x')&&
                ClearVote(pair,'x')>ClearVote(single,'x')&&ClearVote(single,'x',TrendCue+1)==ClearVote(empty,'x',TrendCue+1)&&
                TrendLink(single).Trend.Rate==TrendLink(empty).Trend.Rate&&TrendLink(single).ResolvedTrend.Rate==1,
                "Tek görüntü ortak tahminde yokluk sayılmıyor, aynı kesitteki ikinci nesne ve ham algılama oranı korunuyor");
            var repeated=Fresh();
            CompanyEpisode(repeated,100,"x",true);
            CompanyEpisode(repeated,103,"xy",false,"uncertain");
            CompanyEpisode(repeated,126,"y",false,"uncertain");
            var prior=ClearVote(repeated,'x');
            CompanyEpisode(repeated,146,"y",true);
            var rx=MixedWord(repeated,'x').Receptive;var ry=MixedWord(repeated,'y').Receptive;
            int k=TrendCue-LanguageMemory.ObjectStart;
            Check(!prior.HasValue&&ClearVote(repeated,'x')==1&&ClearVote(repeated,'y')==1&&
                rx.Excluded.Unresolved[k]==1&&ry.Unresolved[k]==2&&repeated.Mind.Language.Valid(repeated.Time),
                "İlk eşleşmeden önceki tekil görüntüler sayılıyor, yakın tekrarla çakışan görüntü yalnız bir kez ayrılıyor");

            // The same timed words in three histories. Omit the camera only
            // in the reference history. An empty view remains a real negative.
            var masked=Fresh();var omitted=Fresh();var absent=Fresh();
            string[] phrases={"xy","uy","xv","uv"};
            for(int i=0;i<180;i++){
                double at=300+20*i;bool lone=i%5==1||i%7==0;
                bool seen=!lone&&((i%2==0)^(i>=117));
                CompanyEpisode(masked,at,phrases[i%4],seen,lone?"uncertain":"");
                CompanyEpisode(omitted,at,phrases[i%4],seen,lone?"missing":"");
                CompanyEpisode(absent,at,phrases[i%4],seen);
            }
            int comparisons=0;
            foreach(char word in "xyuv"){
                var a=CompanyCue(masked,word);var c=CompanyCue(omitted,word);var d=CompanyCue(absent,word);
                var x=a.Reliability;var y=c.Reliability;
                if(ClearVote(masked,word)!=ClearVote(omitted,word)||a.ResolvedTrend.Rate!=c.Trend.Rate||
                    a.ResolvedTrend.LogOdds!=c.Trend.LogOdds||a.Advantage!=d.Advantage||a.Trend.Rate!=d.Trend.Rate||
                    a.Hits!=d.Hits||a.Probes!=d.Probes||x.Savings!=y.Savings||x.Squares!=y.Squares||
                    x.Tests!=y.Tests||x.PoolGain!=y.PoolGain||x.Contribution!=y.Contribution||
                    CompanyCue(masked,word,4).Reliability.Savings!=CompanyCue(absent,word,4).Reliability.Savings)
                    throw new Exception("Belirsiz görüntü sonraki ortak tahmini bozdu · "+word);
                comparisons+=(int)x.Tests;
            }
            Check(comparisons>100&&masked.Mind.Language.Valid(masked.Time)&&ClearVote(masked,'y')!=ClearVote(absent,'y'),
                "180 kesitte ilişki tersine döndüğünde yalnız net görüntüleri alan geçmişle sözcük oyları ve kazançlar eşleşiyor");

            var store=new Store(dir);store.Save(masked);
            var copy=Store.Read(store.FileName);var xml=XDocument.Load(store.FileName);
            xml.Descendants("ResolvedTrend").Remove();
            xml.Descendants().Attributes("Unresolved").Where(a=>a.Parent.Name.LocalName!="CameraGain").Remove();
            xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName);
            Check(legacy.Mind.Language.ReceptivePool.Unresolved==null&&CompanyCue(legacy,'x').ResolvedTrend==null&&
                ClearVote(legacy,'x')==CompanyCue(legacy,'x').Forecast(legacy.Mind.Language.ReceptivePool,MixedWord(legacy,'x').Receptive),
                "Eski kaydın eksik kamera geçmişi puan aralığından uydurulmuyor");
            foreach(var b in new[]{masked,copy,legacy}){
                CompanyEpisode(b,4000,"xy",false,"uncertain");
                CompanyEpisode(b,4030,"xy",true);
            }
            Check(ClearVote(copy,'x')==ClearVote(masked,'x')&&CompanyCue(copy,'x').Reliability.Savings==
                CompanyCue(masked,'x').Reliability.Savings&&legacy.Mind.Language.ReceptivePool.Unresolved[k]==1&&
                legacy.Mind.Language.Valid(legacy.Time),"Net görüntü belleği kayıttan sürüyor, eski kayıtta yalnız yeni belirsizlik sayılıyor");
            var m=copy.Mind.Language;var pool=m.ReceptivePool;var unit=MixedWord(copy,'x').Receptive;
            long active=unit.Unresolved[k];var old=pool.Unresolved;
            pool.Unresolved=new long[old.Length-1];bool invalid=!m.Valid(copy.Time);pool.Unresolved=old;
            unit.Unresolved[k]=-1;invalid&=!m.Valid(copy.Time);
            unit.Unresolved[k]=old[k]+1;invalid&=!m.Valid(copy.Time);unit.Unresolved[k]=active;
            rx.Excluded.Unresolved[k]=2;invalid&=!repeated.Mind.Language.Valid(repeated.Time);
            CompanyCue(copy,'x').ResolvedTrend.Rate=double.NaN;
            Check(invalid&&!m.Valid(copy.Time),"Eksik dizi, tutarsız tekil görüntü sayıları ve bozuk yakın tahmin reddediliyor");
        }

        static ReceptiveSynapse CompanyCue(Bird b,char word,int cue=TrendCue){
            return b.Mind.Language.Lookup(Symbol(word).Key).Receptive.Links.Single(l=>l.Cue==cue);
        }
        static void CompanyEpisode(Bird b,double at,string sentence,bool hit,string kind=""){
            At(b,at);
            var m=b.Mind.Language;var scene=new double[LanguageMemory.Dimensions];
            scene[3]=scene[4]=scene[TrendCue]=hit?1:0;
            var tokens=OrderedTokens(sentence);
            if(kind=="partial")tokens.Last().OmittedEnds=new[]{double.NaN};
            var w=m.Learn(b,tokens,scene,at,"a",null,sensors:ReceptiveMemory.Screen,
                clock:kind=="untimed"?(WordClock?)null:new WordClock(at,0,0,3));
            if(w!=null&&kind!="missing")
                m.ReceptivePool.Observe(w,scene,ReceptiveMemory.Camera,
                    kind=="uncertain"?new HashSet<int>{TrendCue}:null);
        }
        static void EnsembleChecks(string dir){
            var b=Fresh();var m=b.Mind.Language;var pool=m.ReceptivePool;
            var reversed=Fresh();var tied=Fresh();
            int seed=b.Seed;var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
            // Both Y and V occur with and without the cue. X alone
            // distinguishes the two outcomes. Duplicate X inside each clip.
            string[] phrases={"xy","uy","xv","uv"};
            for(int i=0;i<96;i++){
                double at=100+20*i;bool hit=i%2==0;
                string text=phrases[i%4];
                CompanyEpisode(b,at,text,hit);
                CompanyEpisode(reversed,at,""+text[1]+text[0]+text[0],hit);
                CompanyEpisode(tied,at,hit?"xy":"uv",hit);
            }
            var x=CompanyCue(b,'x');var y=CompanyCue(b,'y');
            var xr=x.Reliability;var yr=y.Reliability;var copyX=CompanyCue(reversed,'x').Reliability;
            Check(xr.Tests==46&&yr.Tests==23&&xr.Savings>0&&yr.Savings<0&&xr.Weight()>1&&yr.Weight()==1&&
                xr.PoolGain>0&&xr.Contribution>0&&yr.Contribution<0&&CompanyCue(tied,'x').Reliability==null,
                "Birlikte duyulan iki sözden öngörüyü iyileştiren ayrılıyor, aynı tahminler yarışmıyor");
            Check(xr.Tests==copyX.Tests&&xr.Savings==copyX.Savings&&xr.PoolGain==copyX.PoolGain&&
                xr.Contribution==copyX.Contribution&&x.Probes==47&&x.Hits==48&&pool.Windows.All(n=>n==96)&&
                CompanyCue(b,'x',3).Reliability.Savings==xr.Savings&&CompanyCue(b,'x',4).Reliability.Tests==xr.Tests,
                "Sıra, aynı kesitteki tekrar ve ayrı teslim edilen kamera tek gözlemin ağırlığını çoğaltmıyor");
            Check(seed==b.Seed&&action==b.Action&&goal==b.Target&&intent==b.Mind.Intention&&m.Valid(b.Time),
                "Ortak duyusal tahmin geçerli bellekte hedef, eylem, niyet ve rastgele sayı tüketimini koruyor");

            var ux=m.Lookup(Symbol('x').Key).Receptive;var uy=m.Lookup(Symbol('y').Key).Receptive;
            double a=x.Forecast(pool,ux),c=y.Forecast(pool,uy),equal=(a+c)*.5;
            double blended=(a*xr.Weight()+c*yr.Weight())/(xr.Weight()+yr.Weight());
            double sum=xr.Savings,square=xr.Squares,total=xr.PoolGain*xr.Tests,partial=xr.Contribution*xr.Tests;
            CompanyEpisode(b,2020,"xy",false);
            double difference=equal*equal-a*a;
            Check(xr.Tests==47&&blended>equal&&Near(xr.Savings,sum*15/16+difference)&&
                Near(xr.Squares,square*225/256+difference*difference)&&Near(xr.PoolGain*xr.Tests-total,equal*equal-blended*blended)&&
                Near(xr.Contribution*xr.Tests-partial,c*c-blended*blended),
                "Karşı örnekte her iki tahmin ve bir söz dışarıda bırakıldığındaki hata, öğrenmeden önceki değerlerden hesaplanıyor");
            CompanyEpisode(b,2040,"xy",false,"uncertain");
            CompanyEpisode(b,2060,"xy",false,"missing");
            Check(xr.Tests==47&&CompanyCue(b,'x',3).Reliability.Tests==49&&ux.Trials[2]==50,
                "Belirsiz veya eksik kamera görüntüsü ortak tahmini puanlamıyor, bağımsız olay ölçümü sürüyor");
            CompanyEpisode(b,2080,"xy",false,"partial");
            CompanyEpisode(b,2100,"xy",false,"untimed");
            CompanyEpisode(b,2120,"p",false);CompanyEpisode(b,2124,"pxy",true);
            CompanyEpisode(b,2124,"pxy",true);
            Check(xr.Tests==47&&CompanyCue(b,'x',3).Reliability.Tests==49&&m.Valid(b.Time),
                "Elenen, zamansız, yakın tekrarlı veya yeniden gönderilen kesit yeni karşılaştırma oluşturmuyor");
            var store=new Store(dir);store.Save(b);
            var restored=Store.Read(store.FileName);var saved=CompanyCue(restored,'x').Reliability;
            var xml=XDocument.Load(store.FileName);xml.Descendants("Reliability").Remove();xml.Save(store.FileName);
            var old=Store.Read(store.FileName);var baseline=CompanyCue(old,'x');bool empty=baseline.Reliability==null;
            foreach(var bird in new[]{b,restored,old})CompanyEpisode(bird,2150,"xy",true);
            Check(saved.Tests==48&&saved.Savings==xr.Savings&&saved.Squares==xr.Squares&&saved.PoolGain==xr.PoolGain&&
                saved.Contribution==xr.Contribution&&empty&&baseline.Reliability.Tests==1&&baseline.Reliability.Weight()==1&&
                baseline.Reliability.PoolGain==0&&baseline.Hits==x.Hits&&baseline.Advantage==x.Advantage,
                "Kayıt sonrası ilk kazanç korunuyor, eski kayda ortak tahmin geçmişi uydurulmuyor");
            var mem=restored.Mind.Language;
            saved.Tests=999;bool count=!mem.Valid(restored.Time);saved.Tests=48;
            saved.Squares=0;bool moment=!mem.Valid(restored.Time);saved.Squares=xr.Squares;
            saved.Savings=double.NaN;bool bad=!mem.Valid(restored.Time);saved.Savings=xr.Savings;
            saved.PoolGain=double.PositiveInfinity;bool gain=!mem.Valid(restored.Time);saved.PoolGain=xr.PoolGain;
            saved.Contribution=-1.01;
            Check(count&&moment&&bad&&gain&&!mem.Valid(restored.Time),
                "Aşırı sayaç, tutarsız hata toplamı ve geçersiz ortak tahmin puanları reddediliyor");
            var trend=new CueReliability();
            for(int i=0;i<2;i++)trend.Score(.25,0,.25,1);
            bool neutral=trend.Weight()==1;
            for(int i=0;i<250;i++)trend.Score(.05,0,.25,1);
            bool high=trend.Weight()>5&&trend.Valid(252);
            for(int i=0;i<16;i++)trend.Score(.64,1,.25,0);
            Check(neutral&&high&&trend.Weight()==1&&trend.Valid(268),
                "İki başarılı tahmin üstünlük sağlamıyor, kalıcı karşı örnekler öğrenilmiş üstünlüğü kaldırıyor");
            EnsembleTransferChecks();
        }
        static void EnsembleTransferChecks(){
            // The first and second sets of words have never been combined
            // across families. Preserve the learned estimates for all probes.
            double equal=0,learned=0;
            int wins=0,total=0;
            for(int run=0;run<128;run++){
                var rng=new Random(511361+2063*run);
                var m=new LanguageMemory();var pool=m.ReceptivePool;
                var words=Enumerable.Range(0,12).Select(i=>new WordExperience{
                    Key="w"+i,Voice=new Motif{Number=-i-1}}).ToArray();
                m.Entries.AddRange(words);
                var tokens=OrderedTokens("abc");var scene=new double[LanguageMemory.Dimensions];
                double delta=0;
                for(int i=0;i<208;i++){
                    int j=i-192;
                    int a=j<0?rng.Next(4):j/4;
                    int b=4+(j<0?(a&2)+rng.Next(2):((a&2)^2)+(j/2%2));
                    int c=8+(j<0?(a&2)+rng.Next(2):((a&2)^2)+(j%2));
                    double at=60+17*i;
                    var w=new ReceptiveWindow{At=at,Session="r"};
                    w.Active.Add(words[a]);w.Active.Add(words[b]);w.Active.Add(words[c]);
                    for(int t=0;t<3;t++)tokens[t].Key=w.Active[t].Key;
                    w.RecordSequence(m,tokens,new WordClock(at,0,0,1.5),at);
                    double p=a%2==1?.85:.15;
                    if(j<0){
                        scene[TrendCue]=rng.NextDouble()<p?1:0;
                        pool.Observe(w,scene,ReceptiveMemory.Events|ReceptiveMemory.Camera);
                        continue;
                    }
                    var forecast=CueEnsemble.Predict(w,pool,ReceptiveMemory.Camera)[TrendCue];
                    if(forecast==null)continue;
                    // Expected squared error under the specified Bernoulli cue.
                    double baseline=Math.Pow(forecast.Equal-p,2)+p*(1-p);
                    double revised=Math.Pow(forecast.Forecast-p,2)+p*(1-p);
                    equal+=baseline;learned+=revised;delta+=baseline-revised;total++;
                }
                if(delta>0)wins++;
                if(pool.Windows[2]!=192)throw new Exception("Tahmini okumak gözlem saydı");
            }
            Console.WriteLine("    Üç sözcüklü yeni diziler · {0} karşılaştırma, {1}/128, {2:F6} → {3:F6}",
                total,wins,equal/total,learned/total);
            Check(total>=2000&&wins>=115&&learned<.90*equal,
                "Önceki birlikteliklerin dışında üç sözcüğün ortak tahmini yeni birleşimlerde daha az yanılıyor");
        }
        static void CompanyCollisionChecks(){
            // Force both projections of the companion and the target to collide.
            int alias=Enumerable.Range(2,2048).First(i=>ReceptiveCompany.Tag(-i)==ReceptiveCompany.Tag(-1));
            var a=new WordExperience{Voice=new Motif{Number=-1}};
            var z=new WordExperience{Voice=new Motif{Number=-alias}};
            var pool=new ReceptiveMemory();var scene=new double[LanguageMemory.Dimensions];scene[1]=1;
            var window=new ReceptiveWindow();window.Active.Add(a);window.Active.Add(z);
            pool.Observe(window,scene,ReceptiveMemory.Events);
            window.Active.Remove(z);window.Repeated.Add(z);pool.Observe(window,scene,ReceptiveMemory.Events);
            var ca=a.Receptive.Links.Single().Company;var cz=z.Receptive.Links.Single().Company;
            Check(ca.Measured==2&&ca.Alone==0&&ca.MinimumOmissions()==0&&cz.Measured==1&&cz.MinimumOmissions()==0,
                "İki bölmede aynı yere düşen sözcük, tekrarında da sahte tekil gözlem oluşturmuyor");
            int checks=0;var rng=new Random(247711);
            for(int s=0;s<128;s++){
                var c=new ReceptiveCompany();var counts=new int[40];long previous=0;
                for(int j=0;j<80;j++){
                    uint tags=0;int size=rng.Next(10);
                    foreach(int id in Enumerable.Range(0,size).Select(q=>rng.Next(counts.Length)).Distinct()){
                        tags|=ReceptiveCompany.Tag(-1-id);counts[id]++;
                    }
                    c.Observe(tags);long bound=c.MinimumOmissions();
                    if(!c.Valid(j+1)||bound<previous||bound<c.Alone||bound>j+1-counts.Max())
                        throw new Exception("Eşlikçi alt sınırı "+s+" "+j);
                    previous=bound;checks++;
                }
            }
            Check(checks==10240,"10.240 adımda sıkıştırılmış sayaç hiçbir eşlikçinin yokluğunu tam sayıma göre abartmıyor");
        }
        static void CompanyStorageChecks(string dir){
            var b=CompanySequence("split");var store=new Store(Path.Combine(dir,"eslikci"));store.Save(b);
            var restored=Store.Read(store.FileName);var copy=TrendLink(restored).Company;
            Check(copy.Measured==96&&copy.MinimumOmissions()==32&&copy.Bins.SequenceEqual(TrendLink(b).Company.Bins),
                "Bağlam sayıları yeniden açılınca korunuyor");
            var doc=XDocument.Load(store.FileName);doc.Descendants("Company").Remove();doc.Save(store.FileName);
            var legacy=Store.Read(store.FileName);var link=TrendLink(legacy);bool empty=link.Company==null;
            foreach(var bird in new[]{b,restored,legacy})MixedSample(bird,5300,true,'x','x');
            Check(empty&&link.Hits==97&&link.Company.Measured==1&&link.Company.Alone==1&&link.Company.Bins==null&&
                copy.MinimumOmissions()==33&&copy.Measured==97&&link.Advantage==TrendLink(b).Advantage&&
                copy.Bins.SequenceEqual(TrendLink(b).Company.Bins),"Eski kaydın 96 eşleşmesine eşlikçi geçmişi uydurulmuyor");
            store.Save(legacy);
            Check(TrendLink(Store.Read(store.FileName)).Company.MinimumOmissions()==1,"Tek sözcüklü gözlem boş bölme dizisi gerektirmiyor");
            var m=restored.Mind.Language;var bins=copy.Bins;
            copy.Measured=98;bool excessive=!m.Valid(restored.Time);copy.Measured=97;
            copy.Bins=new long[31];bool shortRow=!m.Valid(restored.Time);
            copy.Bins=new long[32];copy.Bins[0]=96;bool noSecond=!m.Valid(restored.Time);
            copy.Bins=bins;copy.Bins[0]=97;bool overflow=!m.Valid(restored.Time);
            copy.Bins[0]=-1;
            Check(excessive&&shortRow&&noSecond&&overflow&&!m.Valid(restored.Time),
                "Gözlemi aşan, eksik, tek taraflı veya negatif bağlam sayıları reddediliyor");
        }
    }
}
