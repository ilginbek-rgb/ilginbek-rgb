using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static ReceptiveSynapse TransferLink(LanguageMemory memory,int cue){
            return memory.Lookup(Symbol('x').Key).Receptive.Links.Single(l=>l.Cue==cue);
        }
        static void ContextTransferChecks(string dir){
            var b=Fresh();var m=b.Mind.Language;var pool=m.ReceptivePool;
            var seed=b.Seed;var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
            var windows=new List<ReceptiveWindow>();var scenes=new List<double[]>();
            Action<string,bool> hear=(text,familiar)=>{
                double at=100+17*windows.Count;At(b,at);
                bool present=text.Contains("x");
                var scene=new double[LanguageMemory.Dimensions];
                scene[3]=scene[29]=present?1:0;
                scene[2]=windows.Count<2||!present?1:0;
                scene[4]=familiar&&present?1:0;
                var w=m.Learn(b,OrderedTokens(text),scene,at,"r",null,sensors:ReceptiveMemory.Screen,
                    clock:new WordClock(at,0,0,2));
                windows.Add(w);scenes.Add(scene);
            };
            Action<string,bool,bool> pair=(other,first,old)=>{
                hear(first?"x"+other:other,old);
                hear(first?other:"x"+other,old);
            };
            hear("xa",true);hear("xa",true);
            for(int i=0;i<20;i++)pair("a",i%2==0,true);
            var fixedCue=TransferLink(m,3);var incidental=TransferLink(m,4);var inverse=TransferLink(m,2);
            Check(fixedCue.OrderedForecast>.8&&fixedCue.Transfer==null&&fixedCue.TransferForecast(true)==null,
                "Alışılmış dizide güçlü bir bağ, yeni eşlikçi kanıtı sayılmıyor");
            int tested=0;
            double baseLoss=0,newLoss=0,stableLoss=0,stableRaw=0;
            for(int n=0;n<16;n++){
                bool first=n%2==0;
                string other=new string((char)('b'+n),1+n%2);
                // Read the forecast before either member of this pair.
                double raw=fixedCue.OrderedForecast.Value;
                var stable=fixedCue.TransferForecast(first);var shifted=incidental.TransferForecast(first);
                if(stable.HasValue!=(n>=6)||stable.HasValue!=shifted.HasValue)throw new Exception("Erken aktarım");
                if(stable.HasValue){
                    tested++;
                    stableRaw+=Math.Pow(1-raw,2);
                    stableLoss+=Math.Pow(1-stable.Value,2);
                    baseLoss+=Math.Pow(incidental.OrderedForecast.Value,2);
                    newLoss+=shifted.Value*shifted.Value;
                }
                pair(other,first,false);
                var direct=fixedCue.Transfer;
                if(n==0)Check(Near(direct.First.Energy,raw*raw)&&Near(direct.First.Cross,raw)&&direct.First.Gain==0,
                    "İlk yeni eşlikçide yalnız önceden öğrenilen tahmin puanlanıyor");
                if(n==1)Check(Near(direct.Second.Gain,1-Math.Pow(1-direct.First.Scale*raw,2)),
                    "Ters sıradaki ilk puan henüz kendi sonucunu kullanmıyor");
                for(int j=0;j<4;j++)pair("a",j%2==0,true);
            }
            Console.WriteLine("    Aktarım · {0} çiftte sabit önce / sonra {1:F5} / {2:F5}, bağlama özgü önce / sonra {3:F5} / {4:F5}",
                tested,stableRaw/tested,stableLoss/tested,baseLoss/tested,newLoss/tested);
            Check(tested==10&&stableLoss<.12*tested&&baseLoss>.25*tested&&newLoss==0&&
                fixedCue.TransferForecast(true)>.8&&inverse.TransferForecast(false)<-.8&&incidental.TransferForecast(false)==0,
                "Yeni eşlikçilerde iki yönlü ilişki korunuyor, yalnız eski dizideki ipucu yeni bağlama taşınmıyor");
            // Deliver the camera band after all words have been heard. Live
            // hearing counts now differ from the counts at each utterance.
            for(int i=0;i<windows.Count;i++)pool.Observe(windows[i],scenes[i],ReceptiveMemory.Camera);
            var delayed=TransferLink(m,29);
            Check(delayed.Transfer.First.Count==8&&delayed.Transfer.Second.Count==8&&
                delayed.Transfer.First.Gain==fixedCue.Transfer.First.Gain&&
                delayed.TransferForecast(false)==fixedCue.TransferForecast(false)&&
                m.Valid(b.Time)&&pool.Windows.All(n=>n==windows.Count)&&
                b.Seed==seed&&b.Action==action&&b.Target==goal&&b.Mind.Intention==intent,
                "Geciken kamera aynı 16 çifti buluyor, olay sayısı ve kararlar değişmiyor");
            TransferOrderChecks();
            TransferChangeChecks();
            TransferStorage(dir,b);
            TransferBoundaries();
        }

        static void TransferOrderChecks(){
            var evidence=new ContextTransfer();
            for(int n=0;n<12;n++)evidence.Observe(true,.8,true,false);
            Check(evidence.Forecast(true,.8)==null&&evidence.Forecast(false,.8)==null,
                "Hep aynı sırada gelen ipuçları iki yönlü aktarım kanıtı sağlamıyor");
            for(int n=0;n<4;n++)evidence.Observe(false,.8,false,true);
            Check(evidence.Second.Gain<0&&evidence.Forecast(true,.8)==0&&evidence.Forecast(false,.8)>.7,
                "Ters sıradaki kayıp saklanıyor, her tahmin yalnız karşı sıranın ağırlığını kullanıyor");
            var quiet=new ContextTransfer();
            for(int n=0;n<8;n++)quiet.Observe(n%2==0,0,false,false);
            Check(quiet.Forecast(true,1)==null,"Sıfırdan farklı bir önceki tahmin olmadan aktarım ölçülmüş sayılmıyor");
        }

        static void TransferChangeChecks(){
            foreach(int sign in new[]{1,-1}){
                double raw=.8*sign;
                var rising=new ContextTransfer();var fading=new ContextTransfer();
                double before=0,after=0;
                for(int n=0;n<192;n++){
                    bool first=n%2==0;
                    foreach(var history in new[]{rising,fading}){
                        var source=first?history.Second:history.First;
                        bool linked=(history==rising)==(n>=96);
                        if(n>=96){
                            double outcome=linked?sign:0;
                            before+=Math.Pow(raw*source.Scale-outcome,2);
                            after+=Math.Pow(history.Forecast(first,raw).Value-outcome,2);
                        }
                        history.Observe(first,raw,linked&&sign>0,linked&&sign<0);
                        if(!source.Valid(192))throw new Exception("Geçersiz aktarım özeti");
                    }
                }
                Check(Near(rising.First.Scale,fading.First.Scale)&&Near(rising.Second.Scale,fading.Second.Scale)&&
                    sign*rising.Forecast(true,raw)>.7&&sign*fading.Forecast(true,raw)<.1&&after<before,
                    "Aynı toplamlarla farklı geçmişler ayrılıyor, değişim sonrası hata azalıyor · "+sign);
                // Changing one order cannot change its own prediction.
                double saved=rising.Forecast(true,raw).Value;
                for(int n=0;n<40;n++)rising.Observe(true,raw,false,false);
                Check(rising.Forecast(true,raw)==saved&&sign*rising.Forecast(false,raw)<.15,
                    "Yalnız ters sıranın deneyimi yeni tahmine katılıyor · "+sign);
            }

            var fit=new ContextTransfer();
            for(int i=0;i<96;i++)fit.Observe(i%2==0,.8,true,false);
            var prior=fit.First.Recent;
            double gap=prior.Gap,square=prior.GapSecond;
            long count=prior.Count;
            for(int n=0;n<80;n++){
                fit.Forecast(false,.8);
                fit.Observe(true,0,false,true);
            }
            Check(count==prior.Count&&prior.Gap==gap&&prior.GapSecond==square,
                "Sorgular ve ayırt edici tahmin içermeyen çiftler yakın geçmişi yaşlandırmıyor");
            double expected=Math.Pow(fit.First.Scale*.8,2)-Math.Pow(prior.Scale*.8,2);
            fit.Observe(true,.8,false,false);
            double retention=1-1.0/ReceptiveTrend.Span;
            Check(Near(prior.Gap,gap*retention+expected)&&Near(prior.GapSecond,square*retention+expected*expected)&&
                fit.Forecast(false,.8)==.8,"İki hata öğrenmeden önce ölçülüyor, tek aykırı sonuç kalıcı tahmini silmiyor");

            var varied=new ContextTransfer();var random=new Random(92351);
            for(int i=0;i<10000;i++){
                double raw=i%7==0?0:random.NextDouble()*2-1;
                bool first=random.Next(2)==0;
                var estimate=varied.Forecast(first,raw);
                if(estimate.HasValue&&(estimate.Value*raw<0||Math.Abs(estimate.Value)>Math.Abs(raw)))
                    throw new Exception("Aktarım işaret veya genlik sınırını aştı");
                varied.Observe(first,raw,random.Next(2)==0,random.Next(2)==0);
                if(!varied.First.Valid(10000)||!varied.Second.Valid(10000))throw new Exception("Aktarım sayacı bozuldu");
            }
            Check(true,"10.000 karma ölçümde aktarım işareti koruyor ve ilk tahmini aşmıyor");
        }

        static void TransferStorage(string dir,Bird b){
            var store=new Store(dir);store.Save(b);
            var copy=Store.Read(store.FileName);
            var original=TransferLink(b.Mind.Language,3);var link=TransferLink(copy.Mind.Language,3);
            var x=link.Transfer;double old=x.First.Cross;
            bool same=original.TransferForecast(true)==link.TransferForecast(true)&&
                original.Transfer.First.Gain==x.First.Gain&&copy.Mind.Language.Valid(copy.Time);
            var recent=x.Second.Recent;
            same&=recent.Gap==original.Transfer.Second.Recent.Gap&&recent.Count==original.Transfer.Second.Recent.Count;
            double sum=recent.GapSecond;recent.GapSecond=double.NaN;
            bool bad=!copy.Mind.Language.Valid(copy.Time);recent.GapSecond=sum;
            double energy=recent.Energy;recent.Energy=x.Second.Energy+1;
            bad&=!copy.Mind.Language.Valid(copy.Time);recent.Energy=energy;
            long n=recent.Count;recent.Count=x.Second.Count+1;
            bad&=!copy.Mind.Language.Valid(copy.Time);recent.Count=n;
            x.First.Cross=double.NaN;bad&=!copy.Mind.Language.Valid(copy.Time);x.First.Cross=old;
            x.First.Cross=x.First.Count+1;bad&=!copy.Mind.Language.Valid(copy.Time);x.First.Cross=old;
            var ordered=link.Ordered;link.Ordered=null;
            double prior=link.OrderedGain;link.OrderedGain=0;
            bad&=!copy.Mind.Language.Valid(copy.Time);link.Ordered=ordered;link.OrderedGain=prior;
            var count=x.Second.Count;x.Second.Count=link.Ordered.Pairs.Second.Count;
            bad&=!copy.Mind.Language.Valid(copy.Time);x.Second.Count=count;
            link.Transfer.First.Gain=double.PositiveInfinity;
            Check(same&&bad&&!copy.Mind.Language.Valid(copy.Time),
                "Aktarım ağırlığı kayıttan dönüyor, olanaksız sayım ve geçersiz sonuçlar reddediliyor");
            var xml=XDocument.Load(store.FileName);
            var entries=xml.Descendants("ReceptiveSynapse").Elements("Transfer").ToList();
            bool aggregate=entries.Count>0&&entries.All(e=>e.Elements().Count()==2&&
                e.Elements().All(d=>d.Value==""&&d.Attributes().Count()==4&&d.Elements().Count()<=1&&
                    d.Elements().All(r=>r.Name=="Recent"&&!r.HasElements&&r.Attributes().Count()==5)));
            entries.Elements().Elements("Recent").Remove();xml.Save(store.FileName);
            var oldLink=TransferLink(Store.Read(store.FileName).Mind.Language,3);
            var transfer=oldLink.Transfer;
            double scale=transfer.Second.Scale;
            bool previous=transfer.First.Recent==null&&transfer.Second.Recent==null&&
                oldLink.TransferForecast(true)==scale*oldLink.OrderedForecast.Value;
            transfer.Observe(false,.8,true,false);
            Check(previous&&transfer.Second.Recent.Count==1&&transfer.Second.Recent.Gap==0&&
                transfer.Second.AdaptiveScale==transfer.Second.Scale,
                "Eski toplamlar korunuyor, geçmişin sırası uydurulmuyor ve yeni iz ilk ölçümle başlıyor");
            foreach(var entry in entries)entry.Remove();
            xml.Save(store.FileName);
            var legacy=TransferLink(Store.Read(store.FileName).Mind.Language,3);
            Check(aggregate&&legacy.Transfer==null&&legacy.OrderedForecast==original.OrderedForecast,
                "Yalnız sayısal özetler saklanıyor, eski kayda aktarım başarısı eklenmiyor");
        }

        static void TransferBoundaries(){
            int paths=0;
            foreach(bool earlier in new[]{false,true})
            foreach(string mode in new[]{"new","mixed","repeat","reorder","partial","untimed","overlap","ambiguous","break"}){
                var b=Fresh();var m=b.Mind.Language;int index=0;
                Action<string,bool> hear=(text,test)=>{
                    double at=100+17*index++;At(b,at);
                    var scene=new double[LanguageMemory.Dimensions];
                    bool present=text.Contains("x");
                    scene[29]=present?1:0;
                    var words=OrderedTokens(text);
                    if(test&&mode=="partial")words[0].OmittedEnds=new[]{double.NaN};
                    if(test&&mode=="overlap")words[1].Start=words[0].End-1.0/Acoustics.Rate;
                    var w=m.Learn(b,words,scene,at,test&&mode=="break"&&present?"b":"a",null,
                        clock:test&&mode=="untimed"?(WordClock?)null:new WordClock(at,0,0,2));
                    m.ReceptivePool.Observe(w,scene,ReceptiveMemory.Camera,
                        test&&mode=="ambiguous"&&!present?new HashSet<int>{29}:null);
                };
                hear("xa",false);hear("xa",false);
                for(int i=0;i<8;i++){hear(i%2==0?"xa":"a",false);hear(i%2==0?"a":"xa",false);}
                string shortText=mode=="mixed"?"ab":mode=="repeat"?"aa":"bc";
                string longText="x"+(mode=="reorder"?"cb":shortText);
                hear(earlier?longText:shortText,true);
                hear(earlier?shortText:longText,true);
                var link=TransferLink(m,29);
                if((link.Transfer!=null)!=(mode=="new")||!m.Valid(b.Time))throw new Exception("Aktarım sınırı "+mode+" / "+earlier);
                paths++;
            }
            Check(paths==18,"Her iki sırada eksik, karışık, tekrarlı veya belirsiz bağlam yeni eşlikçi sayılmıyor");
        }
    }
}
