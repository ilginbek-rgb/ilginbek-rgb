using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static SoloVision SoloFor(Bird b,char word){return MixedWord(b,word).Receptive.Solo;}
        static void SettleSolo(Bird b,ReceptiveWindow w,bool seen,bool uncertain=false){
            var input=new double[LanguageMemory.Dimensions];
            input[TrendCue]=seen?1:0;
            b.Mind.Language.ReceptivePool.Observe(w,input,ReceptiveMemory.Camera,
                uncertain?new HashSet<int>{TrendCue}:null);
        }

        // Fill every unresolved slot both ways, including cases with a
        // tie at exactly one endpoint. Do not use the code's inequality.
        static void SoloRangeChecks(){
            int cases=0,lower=0,higher=0,previous=0,miss=0;
            for(int x=0;x<=4;x++)for(int u=0;u<=4-x;u++)
            for(int y=0;y<=5;y++)for(int v=0;v<=5-y;v++){
                var b=Fresh();
                for(int i=0;i<4;i++)CompanyEpisode(b,100+20*i,"x",i<x,i>=4-u?"uncertain":"");
                for(int i=0;i<5;i++)CompanyEpisode(b,200+20*i,"y",i<y,i>=5-v?"uncertain":"");
                bool below=true,above=true;
                for(int i=0;i<(1<<u);i++)for(int j=0;j<(1<<v);j++){
                    int a=x,bits=i,c=y;
                    for(;bits!=0;bits>>=1)a+=bits&1;
                    for(bits=j;bits!=0;bits>>=1)c+=bits&1;
                    int sign=5*a-4*c;
                    below&=sign<0;above&=sign>0;
                }
                var w=DecodeSoloTest(b,350,"xa");
                bool eligible=below||above;
                if((w.SoloTrials!=null)!=eligible||eligible&&(w.SoloTrials.Count!=1||
                    (w.SoloTrials[0].Word<w.SoloTrials[0].Pooled)!=below))
                    throw new Exception("Direction depends on unresolved views");
                if(below)lower++;
                if(above)higher++;
                if(eligible&&x==0)miss++;
                if(x>0&&u<4&&v<5&&x*(5-v)!=y*(4-u)&&!eligible)previous++;
                if(SoloFor(b,'x').BeforeHit.Count!=0)throw new Exception("Premature score");
                SettleSolo(b,w,false);
                if(!b.Mind.Language.Valid(b.Time)||SoloFor(b,'x').BeforeHit.Count!=(eligible&&x==0?1:0))
                    throw new Exception("Unbalanced class");
                cases++;
            }
            Console.WriteLine("    Isolated ranges {0} · lower {1} · higher {2} · new {3} · withheld {4}",
                cases,lower,higher,miss,previous);
            Check(cases==315&&lower==higher&&miss>0&&previous>0,
                "315 gözlem dağılımında belirsiz görüntülerin her olası tamamlanışı aynı yönü desteklemeli");
        }

        static void BeforeHitChecks(string dir){
            var b=IsolatedWords();var m=b.Mind.Language;
            var no=SoloFor(b,'y');
            CompanyEpisode(b,800,"ya",false,"missing");
            CompanyEpisode(b,820,"by",false,"uncertain");
            CompanyEpisode(b,840,"yc",false,"untimed");
            CompanyEpisode(b,860,"yy",false);
            CompanyEpisode(b,880,"ya",false);
            if(no.BeforeHit.Count!=0||no.Find(TrendCue)!=null)throw new Exception("Unexpected evidence");
            var early=DecodeSoloTest(b,900,"yd");var late=DecodeSoloTest(b,920,"ey");
            if(no.BeforeHit.Count!=0||!NearToe(early.SoloTrials.Single().Word,1.0/6)||
                !NearToe(late.SoloTrials.Single().Transfer,.5))throw new Exception("Negative contrast");
            SettleSolo(b,late,false);
            SettleSolo(b,early,false);
            var prior=no.BeforeHit.Single();
            if(prior.Cue!=TrendCue||prior.First.Count!=1||prior.Second.Count!=1||
                !NearToe(prior.First.TransferLoss,.25)||!NearToe(prior.Second.TransferLoss,.25)||
                no.Find(TrendCue)!=null||!m.Valid(b.Time))throw new Exception("Frozen outcomes");
            Check(true,"Eksik veya yinelenen eşlikçi kanıt eklemiyor, ters sırada ulaşan iki görüntü aynı kayda birer kez işleniyor");

            var store=new Store(dir);store.Save(b);
            var restored=Store.Read(store.FileName);
            var doc=XDocument.Load(store.FileName);doc.Descendants("BeforeHit").Remove();doc.Save(store.FileName);
            var old=Store.Read(store.FileName);
            if(SoloFor(old,'y').BeforeHit.Count!=0||!NearToe(DecodeSoloTest(old,950,"yf").SoloTrials.Single().Transfer,.5))
                throw new Exception("Retrofitted evidence");
            foreach(var bird in new[]{b,restored}){
                no=SoloFor(bird,'y');var record=no.BeforeHit.Single();
                var waiting=DecodeSoloTest(bird,960,"fy");
                if(!NearToe(waiting.SoloTrials.Single().Transfer,.45))throw new Exception("Lost opposite score");
                CompanyEpisode(bird,980,"y",false,"uncertain");
                CompanyEpisode(bird,1000,"y",true);
                var measured=no.Find(TrendCue);
                if(no.BeforeHit.Count!=0||measured.Hits!=1||measured.Unclear!=1||
                    measured.First!=record.First||measured.Second!=record.Second)throw new Exception("Reset at first hit");
                SettleSolo(bird,waiting,true);
                if(measured.Second.Count!=2||!NearToe(measured.Second.TransferLoss,.25+.55*.55)||
                    !bird.Mind.Language.Valid(bird.Time))throw new Exception("Regraded delayed trial");
            }
            store.Save(restored);
            var again=Store.Read(store.FileName);
            Check(SoloFor(again,'y').Find(TrendCue).Second.Count==2,
                "İlk doğrulanmış nesne önceki hataları silmiyor, bekleyen tahmin ve eski kayıt korunuyor");

            var bad=IsolatedWords();CompanyEpisode(bad,800,"ya",false);
            no=SoloFor(bad,'y');prior=no.BeforeHit.Single();
            no.BeforeHit.Add(prior);
            if(bad.Mind.Language.Valid(bad.Time))throw new Exception("Duplicate contrast");
            no.BeforeHit.RemoveAt(1);prior.Cue++;
            if(bad.Mind.Language.Valid(bad.Time))throw new Exception("No matching pool evidence");
            prior.Cue--;prior.Second=prior.First;
            if(bad.Mind.Language.Valid(bad.Time))throw new Exception("Reused camera result");
            prior.Second=null;prior.First.Cross=double.NaN;
            Check(!bad.Mind.Language.Valid(bad.Time),"Yinelenen, karşılaştırmasız, aşırı sayılmış veya sayısal olmayan kayıt reddediliyor");
        }

        static void SoloMirrorChecks(){
            for(int mode=0;mode<4;mode++){
                var a=IsolatedWords();var b=IsolatedWords();var m=b.Mind.Language;
                var seed=b.Seed;var decision=b.Mind.Intention;var action=b.Action;var goal=b.Target;
                for(int n=0;n<96;n++){
                    string fresh=((char)(0x400+n)).ToString();
                    var high=DecodeSoloTest(a,800+20*n,n%2==0?"x"+fresh:fresh+"x");
                    var low=DecodeSoloTest(b,800+20*n,n%2==0?"y"+fresh:fresh+"y");
                    var x=high.SoloTrials.Single();var y=low.SoloTrials.Single();
                    if(!NearToe(x.Pooled+y.Pooled,1)||!NearToe(x.Word+y.Word,1)||
                        !NearToe(x.Transfer+y.Transfer,1)||!NearToe(x.Combined+y.Combined,1))
                        throw new Exception("Asymmetric visual estimates");
                    bool hit=mode==0?false:mode==1?n/2%2==0:mode==2?n%2==1:true;
                    SettleSolo(a,high,!hit);SettleSolo(b,low,hit);
                }
                var row=SoloFor(b,'y').BeforeHit.Single();
                double baseline=(row.First.PooledLoss+row.Second.PooledLoss)/96;
                double word=(row.First.WordLoss+row.Second.WordLoss)/96;
                double combined=(row.First.CombinedLoss+row.Second.CombinedLoss)/96;
                Console.WriteLine("    No match {0} · pool {1:R} · single {2:R} · mixed {3:R}",mode,baseline,word,combined);
                if(row.First.Count!=48||row.Second.Count!=48||!NearToe(baseline,.25)||!m.Valid(b.Time)||
                    !a.Mind.Language.Valid(a.Time)||b.Seed!=seed||b.Mind.Intention!=decision||b.Action!=action||b.Target!=goal)
                    throw new Exception("Trials or decisions changed");
                Check(mode==0?word<combined&&combined<baseline:mode==2?combined<baseline&&word>baseline:
                    word>combined&&combined>baseline,"Tek sözcük ve yeni eşlikçi için ters gözlemler simetrik sonuç veriyor · "+mode);
            }
        }
    }
}
