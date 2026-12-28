using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        const int TrendCue=LanguageMemory.ObjectStart+41;
        static void TrendWord(Bird b,char symbol,bool hit,double time,bool observed=true){
            At(b,time);
            var scene=new double[LanguageMemory.Dimensions];scene[TrendCue]=hit?1:0;
            b.Mind.Language.Learn(b,new[]{Symbol(symbol)},scene,time,"t",null,null,null,
                observed?ReceptiveMemory.Camera:0);
        }
        static ReceptiveSynapse TrendLink(Bird b){
            return b.Mind.Language.Lookup(Symbol('x').Key).Receptive.Links.Single(l=>l.Cue==TrendCue);
        }
        static void ReceptiveTrendChecks(string dir){
            var identical=new ReceptiveTrend{Rate=1};double unchanged=identical.LogOdds;
            for(int i=0;i<128;i++)identical.Observe(1,true);
            identical.Observe(1,false);
            Check(identical.LogOdds==unchanged&&identical.Rate==.875,
                "İki eşit tahminin payları kendiliğinden değişmiyor, ilk ters sonuç yakın belleğe bir kez giriyor");
            var sparse=Fresh();var dense=Fresh();var changed=Fresh();
            var group=new[]{sparse,dense,changed};int seed=sparse.Seed;var action=sparse.Action;
            foreach(var b in group)for(int i=0;i<64;i++){
                double t=100+40*i;
                TrendWord(b,'x',i%4!=3,t);TrendWord(b,'y',i%2==0,t+20);
                if(b==dense)for(int j=1;j<10;j++)TrendWord(b,'y',i%2==0,t+20+j);
            }
            var link=TrendLink(sparse);var pool=sparse.Mind.Language.ReceptivePool;
            var unit=sparse.Mind.Language.Lookup(Symbol('x').Key).Receptive;
            double conditional=link.Conditional(64),initial=link.Weight(pool,unit);
            foreach(var b in group)for(int i=0;i<320;i++)TrendWord(b,'y',b==changed,3000+20*i);
            var rival=TrendLink(changed);
            Check(link.Weight(pool,unit)>initial&&rival.Weight(changed.Mind.Language.ReceptivePool,changed.Mind.Language.Lookup(Symbol('x').Key).Receptive)<0&&
                rival.Conditional(64)==conditional&&link.Conditional(64)==conditional&&link.Probes==rival.Probes&&
                link.Advantage==rival.Advantage&&link.Trend.LogOdds==rival.Trend.LogOdds,
                "Sözcük yokken 320 farklı çevre olayı göreli bağı değiştirebilir, kendi olasılığı ve sınama geçmişi aynı kalır");
            double before=link.Advantage,prior=(double)pool.Present[TrendCue]/pool.Windows[2];
            double predicted=link.Forecast(pool,unit);
            foreach(var b in group)TrendWord(b,'x',false,10000);
            Check(Near(link.Advantage,before+(prior*prior-predicted*predicted-before)/12),
                "İlk ters olayın hatası yeni kanıt öğrenilmeden önceki tahminle hesaplanıyor");
            foreach(var b in group)for(int i=1;i<25;i++){
                double t=10000+20*i;TrendWord(b,'x',false,t);
                if(b==dense)for(int j=1;j<10;j++)TrendWord(b,'x',false,t+j);
            }
            double reversed=link.Conditional(89),odds=link.Trend.LogOdds;
            Check(reversed<.16&&link.Hits==48&&link.Probes==88&&reversed==rival.Conditional(89)&&
                TrendLink(dense).Conditional(89)==reversed&&TrendLink(dense).Advantage==link.Advantage&&
                TrendLink(dense).Trend.LogOdds==odds,
                "25 karşı örnek eski sayımları koruyarak tahmini değiştiriyor, sık okuma ve farklı çevre tek başına ek oy vermiyor");
            for(int i=0;i<50;i++){
                TrendWord(sparse,'x',true,11000+i*20,false);
                link.Forecast(pool,unit);
            }
            At(sparse,500000);
            Check(link.Conditional(89)==reversed&&link.Trend.LogOdds==odds&&link.Probes==88&&
                sparse.Mind.Language.Lookup(Symbol('x').Key).Receptive.Trials[2]==89,
                "Eksik kamera, tahmini tekrar okuma ve uzun sessizlik yeni görsel kanıt oluşturmuyor");
            var store=new Store(Path.Combine(dir,"alici-egilim"));store.Save(sparse);
            var copy=Store.Read(store.FileName);var restored=TrendLink(copy);
            Check(restored.Conditional(89)==reversed&&restored.Trend.LogOdds==odds&&restored.Hits==48,
                "Zayıflamış ilişki, yakın gözlemler ve eski sayımlar kayıttan birlikte dönüyor");
            var xml=XDocument.Load(store.FileName);xml.Descendants("Trend").Remove();
            var old=Path.Combine(dir,"egilimsiz.xml");xml.Save(old);
            var legacy=Store.Read(old);var priorLink=TrendLink(legacy);
            Check(priorLink.Trend==null&&Near(priorLink.Conditional(89),48.0/89)&&priorLink.Probes==88,
                "Eski kayıtta sıralaması bilinmeyen gözlemlere geriye dönük yakınlık verilmiyor");
            TrendWord(legacy,'x',false,500010);
            Check(priorLink.Trend!=null&&Near(priorLink.Trend.Rate,(48.0/89)*.875)&&priorLink.Probes==89,
                "Eski kayıt ilk bağımsız örneği geçmiş ortalamadan başlayarak yalnız bir kez işliyor");
            for(int i=0;i<32;i++)foreach(var b in new[]{sparse,copy})TrendWord(b,'x',true,500030+20*i);
            Console.WriteLine("    Koşullu görsel olasılık · başlangıç {0:F5}, 25 ters örnek {1:F5}, 32 dönüş {2:F5}",
                conditional,reversed,link.Conditional(121));
            Check(link.Conditional(121)>.88&&link.Conditional(121)==restored.Conditional(121)&&
                link.Trend.LogOdds==restored.Trend.LogOdds&&link.Hits==80&&sparse.Seed==seed&&sparse.Action==action,
                "Geri dönen bağlam yeniden güçleniyor, kayıt arası sonucu ve eylemi değiştirmiyor");
            restored.Trend.Rate=double.NaN;
            Check(!copy.Mind.Language.Valid(copy.Time),"Sayısal olmayan kısa dönem olasılığı reddediliyor");
            restored.Trend.Rate=.5;restored.Trend.LogOdds=double.PositiveInfinity;
            Check(!copy.Mind.Language.Valid(copy.Time),"Sonsuz tahmin ağırlığı reddediliyor");
            TrendForecastStudy();
            ReturnForecastStudy();
        }
        static void TrendForecastStudy(){
            foreach(string mode in new[]{"reverse","return","stable","fair","streak","shuffle","rare"}){
                double slow=0,combined=0,first=0,oldFirst=0,gainSquares=0;int alarms=0;
                const int sessions=256;
                for(int k=0;k<sessions;k++){
                    var rng=new Random(73276111+1031*k);
                    var targets=new bool[280];
                    for(int j=0;j<targets.Length;j++){
                        double p=mode=="stable"?.8:mode=="rare"?.05:mode=="fair"||mode=="streak"?.5:
                            j<200||mode=="return"&&j>=220?.8:.2;
                        targets[j]=rng.NextDouble()<p;
                        if(mode=="streak"&&j>=200&&j<203)targets[j]=true;
                    }
                    if(mode=="shuffle")for(int i=targets.Length-1;i>0;i--){
                        int j=rng.Next(i+1);bool tmp=targets[i];targets[i]=targets[j];targets[j]=tmp;
                    }
                    var pool=new ReceptiveMemory();
                    var targetWord=new List<WordExperience>{new WordExperience()};
                    var otherWord=new List<WordExperience>{new WordExperience()};
                    var cell=targetWord[0].Receptive;var scene=new double[LanguageMemory.Dimensions];
                    double improvement=0;
                    for(int j=0;j<targets.Length;j++){
                        if(j>=200){
                            var syn=cell.Links.Count==0?null:cell.Links[0];
                            double prior=(double)pool.Present[TrendCue]/(2*j);
                            double old=syn==null?prior:prior+.5*syn.Weight(pool,cell);
                            double next=syn==null?prior:syn.Forecast(pool,cell);
                            int hit=targets[j]?1:0;
                            double a=(hit-old)*(hit-old),b=(hit-next)*(hit-next);
                            slow+=a;combined+=b;improvement+=a-b;
                            int start=mode=="return"?220:200;
                            if(j>=start&&j<start+20){oldFirst+=a;first+=b;}
                            if(j>=203&&Math.Abs(next-.5)>=.2)alarms++;
                        }
                        scene[TrendCue]=targets[j]?1:0;
                        pool.Observe(targetWord,scene,ReceptiveMemory.Events|ReceptiveMemory.Camera);
                        scene[TrendCue]=j%2;
                        pool.Observe(otherWord,scene,ReceptiveMemory.Events|ReceptiveMemory.Camera);
                    }
                    if(!cell.Valid(pool,targets.Length))throw new Exception("Alıcı dizi geçersiz");
                    gainSquares+=Math.Pow(improvement/80,2);
                }
                slow/=sessions*80;combined/=sessions*80;oldFirst/=sessions*20;first/=sessions*20;
                // Paired uncertainty across independent schedules, not individual events.
                double se=Math.Sqrt(Math.Max(0,gainSquares/sessions-Math.Pow(slow-combined,2))/(sessions-1));
                Console.WriteLine("    Sözcük tahmini · {0}, 80 olay {1:F5} → {2:F5}, ilk 20 {3:F5} → {4:F5}, uç tahmin {5}, fark SH {6:F6}",
                    mode,slow,combined,oldFirst,first,alarms,se);
                bool pass=mode=="reverse"?combined<slow*.72:mode=="return"?combined<slow&&first<oldFirst+.065:
                    combined<slow+.002&&((mode!="fair"&&mode!="streak")||alarms<sessions*77*.005);
                Check(pass,"Bağımsız 256 dizide sonraki gözlem için tahmin hatası · "+mode);
            }
        }
    }
}
