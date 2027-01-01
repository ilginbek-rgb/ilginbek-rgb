using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird IsolatedWords(bool constant=false){
            var b=Fresh();
            for(int i=0;i<32;i++)
                CompanyEpisode(b,100+20*i,i%2==0?"x":"y",constant||i%2==0);
            return b;
        }
        static ReceptiveWindow DecodeSoloTest(Bird b,double at,string sentence){
            At(b,at);
            return b.Mind.Language.Learn(b,OrderedTokens(sentence),new double[LanguageMemory.Dimensions],
                at,"a",null,clock:new WordClock(at,0,0,3));
        }
        static SoloObject IsolatedLink(Bird b){
            return MixedWord(b,'x').Receptive.Solo.Find(TrendCue);
        }
        static void SoloCameraChecks(){
            int cases=0;
            foreach(bool positive in new[]{false,true})
            foreach(bool late in new[]{false,true})foreach(string mode in new[]{"seen","missing","single","empty"}){
                var b=IsolatedWords();var scenes=b.Attention.Language;
                At(b,CoverageOrigin);scenes.NewCameraSeries(CoverageOrigin);
                CoverageFrame(b,0);
                var ep=scenes.Begin(b,"a",clock:new WordClock(CoverageOrigin,0,0,1.5));
                var tokens=OrderedTokens(positive?"xa":"ya").ToList();
                if(!late)scenes.Recognized(b,ep,tokens);
                if(mode!="missing"){
                    CoverageFrame(b,1,mode=="single"||mode=="seen");CoverageFrame(b,2,mode=="seen");
                    CoverageFrame(b,4);CoverageFrame(b,6);
                }
                At(b,CoverageOrigin+10);
                if(late)scenes.Recognized(b,ep,tokens);
                scenes.Tick(b);scenes.Tick(b);
                var before=SoloFor(b,'y').BeforeHit.SingleOrDefault();
                var score=positive?IsolatedLink(b).First:before==null?null:before.First;
                if(!b.Mind.Language.Valid(b.Time)||((score==null)!=(mode=="missing"||mode=="single"))||
                    score!=null&&(score.Count!=1||!NearToe(score.WordLoss,((mode=="seen")==positive?1:25)/36.0)))
                    throw new Exception("Acquisition or decoder timing");
                cases++;
            }
            Check(cases==16,"Her iki yönde erken ve geç çözümde iki kare, boş görüntü, tek kare ve eksik akış ayrılıyor");
        }
        static void SoloVisionChecks(string dir){
            PairedSightChecks(Path.Combine(dir,"pair-vision"));
            SoloRangeChecks();
            SoloMirrorChecks();
            BeforeHitChecks(Path.Combine(dir,"contrasts"));
            SoloCameraChecks();
            var flat=IsolatedWords(true);
            Check(DecodeSoloTest(flat,800,"xa").SoloTrials==null,
                "Her tek sözcükle görülen aynı nesne sırf örnek sayısı farklı diye ayırt edici sayılmıyor");

            var b=IsolatedWords();var m=b.Mind.Language;var pool=m.ReceptivePool;
            var row=IsolatedLink(b);var solo=MixedWord(b,'x').Receptive.Solo;
            CompanyEpisode(b,800,"x",false,"uncertain");
            CompanyEpisode(b,820,"x",false,"missing");
            CompanyEpisode(b,840,"x",false,"untimed");
            CompanyEpisode(b,860,"x",false,"partial");
            CompanyEpisode(b,880,"xx",false);
            CompanyEpisode(b,900,"xy",true);
            CompanyEpisode(b,920,"x",true);
            CompanyEpisode(b,925,"xz",true);
            CompanyEpisode(b,940,"xa",false,"uncertain");
            CompanyEpisode(b,960,"xa",true);
            CompanyEpisode(b,980,"xbc",true);
            if(row.First!=null||row.Second!=null||solo.Windows!=18||row.Hits!=17||row.Unclear!=1||
                pool.Solo.Windows!=34||!m.Valid(b.Time))throw new Exception("Ineligible isolated observation");
            Check(true,"Eksik, zamansız, tekrarlı ve belirsiz gözlemler yeni eşlikçi kanıtı üretmiyor");

            var first=DecodeSoloTest(b,1000,"xd");var late=DecodeSoloTest(b,1020,"ex");
            var trial=late.SoloTrials.Single();
            // Both frozen before the first score. A new hearing of E
            // cannot revoke its original novelty at delayed settlement.
            if(trial.First||!NearToe(trial.Pooled,17.0/33)||trial.Transfer!=trial.Pooled)
                throw new Exception("Unexpected initial transfer");
            var frame=new double[LanguageMemory.Dimensions];frame[TrendCue]=1;
            pool.Observe(first,frame,ReceptiveMemory.Camera);
            CompanyEpisode(b,1040,"e",false);
            pool.Observe(late,frame,ReceptiveMemory.Camera);
            if(row.Second.Count!=1||row.First.Count!=1||late.SoloTrials!=null||
                !NearToe(row.Second.TransferLoss,Math.Pow(1-17.0/33,2))||!m.Valid(b.Time))
                throw new Exception("Prediction leaked across camera delivery");
            Check(true,"Geç gelen görüntü, sözcük çözüldüğündeki yeniliği ve karşı sıranın o anki ağırlığını koruyor");

            // One ambiguous class and one positive in the same camera
            // interval. Their training clocks must advance independently.
            var add=DecodeSoloTest(b,1060,"x");
            frame[TrendCue]=0;frame[TrendCue+1]=1;
            var unknown=new HashSet<int>{TrendCue};
            pool.Observe(add,frame,ReceptiveMemory.Camera,unknown);
            var two=DecodeSoloTest(b,1080,"xf");
            if(two.SoloTrials.Count!=2)throw new Exception("Missing second class");
            var before=pool.Solo.Comparison;
            pool.Observe(two,frame,ReceptiveMemory.Camera,unknown);
            Check(pool.Solo.Comparison.Windows==before.Windows+1&&pool.Solo.Comparison.Classes==before.Classes+1&&
                solo.Find(TrendCue+1).First.Count==1&&row.First.Count==1&&row.Unclear==2&&m.Valid(b.Time),
                "Belirsiz nesne aynı görüntüde doğrulanan komşunun öğrenmesini durdurmuyor");

            var store=new Store(dir);store.Save(b);
            var restored=Store.Read(store.FileName);
            var doc=XDocument.Load(store.FileName);doc.Descendants("Solo").Remove();doc.Save(store.FileName);
            var old=Store.Read(store.FileName);
            if(old.Mind.Language.ReceptivePool.Solo!=null||MixedWord(old,'x').Receptive.Solo!=null||
                !old.Mind.Language.Valid(old.Time)||!NearToe(IsolatedLink(restored).First.Scale,row.First.Scale))
                throw new Exception("Unexpected restored memory");
            foreach(var bird in new[]{b,restored,old})CompanyEpisode(bird,1100,"gx",true);
            Check(IsolatedLink(restored).Second.TransferLoss==row.Second.TransferLoss&&
                old.Mind.Language.ReceptivePool.Solo==null&&old.Mind.Language.Valid(old.Time),
                "Sözcük tek başına duyulmadan eski kayda tekil görme geçmişi eklenmiyor");
            var bad=IsolatedLink(restored);bad.First.Energy=double.NaN;
            if(restored.Mind.Language.Valid(restored.Time))throw new Exception("Invalid transfer energy");
            pool.Solo.Windows--;
            Check(!m.Valid(b.Time),"Tek sözcük toplamları ve bozuk aktarım katsayıları denetleniyor");

            for(int mode=0;mode<3;mode++){
                var test=IsolatedWords();var link=IsolatedLink(test);
                var lang=test.Mind.Language;
                var seed=test.Seed;var decision=test.Mind.Intention;var action=test.Action;var goal=test.Target;
                double loss=0,mixed=0;var sum=new double[2];var energy=new double[2];
                // Independent multiplicative updates, separate by position.
                double[,] weights={{1,1,1},{1,1,1}};
                for(int i=0;i<96;i++){
                    int side=i%2;
                    string token=((char)(0x400+i)).ToString();
                    var window=DecodeSoloTest(test,800+i*20,side==0?"x"+token:token+"x");
                    var p=window.SoloTrials.Single();
                    double target=mode==0?1:mode==1?i/2%2:1-side;
                    double scale=Math.Max(0,Math.Min(1,sum[1-side]/(1+energy[1-side])));
                    double expected=.5+scale/3;
                    double[] values={.5,5.0/6,expected};
                    double numerator=0,denominator=0;
                    for(int j=0;j<3;j++){
                        numerator+=weights[side,j]*values[j];denominator+=weights[side,j];
                        weights[side,j]*=Math.Exp(-Math.Pow(target-values[j],2));
                    }
                    double combined=numerator/denominator;
                    mixed+=Math.Pow(target-combined,2);
                    if(p.First!=(side==0)||!NearToe(p.Pooled,.5)||!NearToe(p.Word,5.0/6)||
                        !NearToe(p.Transfer,expected)||!NearToe(p.Combined,combined))
                        throw new Exception("Wrong order, scale or prior");
                    loss+=(target-expected)*(target-expected);
                    sum[side]+=(target-.5)/3;energy[side]+=1.0/9;
                    var seen=new double[LanguageMemory.Dimensions];seen[TrendCue]=target;
                    lang.ReceptivePool.Observe(window,seen,ReceptiveMemory.Camera);
                }
                double word=link.First.WordLoss+link.Second.WordLoss;
                double baseline=link.First.PooledLoss+link.Second.PooledLoss;
                double adapted=link.First.TransferLoss+link.Second.TransferLoss;
                Console.WriteLine("    Solo {0} · baseline {1:R} · isolated {2:R} · opposite {3:R} · mixed {4:R}",
                    mode,baseline/96,word/96,adapted/96,mixed/96);
                if(!NearToe(link.First.CombinedLoss+link.Second.CombinedLoss,mixed))
                    throw new Exception("Incorrect joint loss");
                if(link.First.Count!=48||link.Second.Count!=48||!NearToe(loss,adapted)||!NearToe(baseline,24)||
                    lang.ReceptivePool.Solo.Windows!=32||!lang.Valid(test.Time)||test.Seed!=seed||
                    test.Mind.Intention!=decision||test.Action!=action||test.Target!=goal)
                    throw new Exception("Changed training or choice");
                Check(mode==0?word<mixed&&mixed<adapted&&adapted<baseline:
                    mode==1?NearToe(adapted,baseline)&&baseline<mixed&&mixed<word:
                    adapted>baseline&&adapted>word&&mixed<baseline,
                    new[]{"Yeni eşlikçilerle süren bağda sözcük geçmişi daha erken yarar sağlıyor",
                        "Eşlikçi değişince kaybolan bağda karşı sıranın ağırlığı küçük kalıyor",
                        "Sıraya bağlı örneklerde karşı sıradan aktarımın hata maliyeti görünür kalıyor"}[mode]);
            }
        }
    }
}
