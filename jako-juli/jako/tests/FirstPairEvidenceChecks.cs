using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void FirstPairEvidenceChecks(string dir){
            PairGapChecks(Path.Combine(dir,"eksik-ses"));
            PairCalibrationChecks(Path.Combine(dir,"aktarim"));
            var b=Fresh();var m=b.Mind.Language;PairSeries(b,25);
            var word=Learned(b,'a');var link=word.PairLink;
            var seed=b.Seed;var action=b.Action;var intent=b.Mind.Intention;
            var env=m.Pairs;int original=env.Transfer.Pairs.Count;
            Func<int,bool,RoomItem[]> pair=(id,match)=>new[]{Cutout(id,1,1,72),Cutout(72,match?1:2,2,90)};
            Check(original==5&&link.Transfer==null&&PairCue(b,"a",0)>.5,
                "Yüz tanıdık deneme güçlü bir aday üretse bile ilk karşılaşma başarısı yazmaz");
            FieldTrial(b,pair(65,false),"a");var ev=link.Transfer;
            Check(ev!=null&&ev.Trials[1]==1&&ev.Correct[1]==0&&ev.Reliability(1)<.7&&env.Transfer.Pairs.Count==original+1,
                "Yeni sınıf çiftinde ilk yanlış öngörü güveni azaltır, oturum içinde kendini doğrulayamaz");
            var reversed=pair(65,true);Array.Reverse(reversed);
            FieldTrial(b,reversed,"aa");
            Check(ev.Trials[1]==1&&ev.Correct[1]==0&&Near(ev.Recent[1],-1),
                "Aynı çiftin yeri, rengi ve sözün tekrar sayısı değişse de ilk deneme değişmez");
            FieldTrial(b,pair(66,false),"a");
            double low=ev.Reliability(1);
            FieldTrial(b,pair(67,true),"a");FieldTrial(b,pair(68,true),"a");
            Check(ev.Trials[1]==4&&ev.Correct[1]==2&&ev.Reliability(1)>low&&
                ev.Trials[0]==0&&ev.Trials[2]==0&&ev.Trials[3]==0,
                "Yeni çiftlerde tutarlı kanıt zayıflayan beklentiyi onarır, denenmeyen eksenlere aktarılmaz");
            // If another word already accompanied a comparison, a later change
            // of label does not make the pair new to the visual system.
            FieldTrial(b,pair(69,true),"z");FieldTrial(b,pair(69,true),"a");
            Check(ev.Trials[1]==4&&env.Transfer.Pairs.Count==original+5,
                "Aynı iki sınıfa başka bir söz eşlik ettiğinde de yeniden ilk karşılaşma sayılmaz");
            var store=new Store(dir);store.Save(b);var restored=Store.Read(store.FileName);
            var saved=Learned(restored,'a').PairLink.Transfer;
            Check(saved.Trials.SequenceEqual(ev.Trials)&&saved.Correct.SequenceEqual(ev.Correct)&&
                saved.Recent.SequenceEqual(ev.Recent)&&restored.Mind.Language.Pairs.Transfer.Pairs.SequenceEqual(env.Transfer.Pairs),
                "İlk karşılaşmalar, doğrular ve yanlışlar kayıttan döner");
            FieldTrial(restored,pair(65,true),"a");Check(saved.Trials[1]==4,"Yeniden açılış tanıdık sınıf çiftini yeni yapmaz");
            var doc=XDocument.Load(store.FileName);doc.Descendants("Transfer").Remove();doc.Save(store.FileName);
            var legacy=Store.Read(store.FileName);var oldEnv=legacy.Mind.Language.Pairs;long prev=oldEnv.Clock;
            FieldTrial(legacy,pair(68,true),"a");
            Check(oldEnv.Transfer.Since==prev+1&&oldEnv.Transfer.Pairs.Count==1&&Learned(legacy,'a').PairLink.Transfer.Trials[1]==1,
                "Eski kayıtta ölçümün başlangıcı açıkça kaydedilir, geçmiş denemeler tahmin edilmez");
            ev.Correct[1]=ev.Trials[1]+1;Check(!m.Valid(b.ObservationTime),"Denemeden fazla isabet içeren kayıt reddedilir");ev.Correct[1]=2;
            env.Transfer.Pairs.Add(env.Transfer.Pairs.Last());Check(!m.Valid(b.ObservationTime),"Tekrarlı sınıf çifti listede ikinci kez geçemez");
            Check(seed==b.Seed&&action==b.Action&&intent==b.Mind.Intention&&b.VocalMotif==0,
                "İlk örneğe aktarım ölçümü hareket, niyet veya ses seçmez");
        }

        static Bird GapHistory(RoomItem[][][] bank,int axis,bool equal,string mode){
            var bird=Fresh();var scene=bird.Attention.Language;
            var seed=bird.Seed;var action=bird.Action;var goal=bird.Target;var intent=bird.Mind.Intention;
            var y=PartialMention(mode=="before"?.25-1.0/Acoustics.Rate:mode=="edge"?.25:.32);
            for(int round=0;round<bank.Length;round++)for(int cell=0;cell<4;cell++){
                bool target=((cell&(1<<axis))!=0)==equal;
                bool gap=mode=="positive"?target:mode!="clean"&&!target&&(mode!="recover"||round<6);
                double at=bird.ObservationTime+24;
                var items=bank[round][cell];
                PresentField(bird,items,at-1.25);
                var turn=scene.Begin(bird,"d",clock:new WordClock(at,0,0,1.5));
                var words=new System.Collections.Generic.List<HeardWord>();
                // Q ended before this comparison. It is already excluded,
                // so a gap cannot subtract it again or turn it into a hit.
                words.Add(TimedSymbol('q',.01,.14));
                words.Add(gap?y:TimedSymbol('y',.4,.81));
                if(target)words.Add(TimedSymbol('x',.86,1.1));
                if(mode=="dense")words.Add(TimedSymbol('y',1.18,1.4));
                scene.Recognized(bird,turn,words);
                if(mode=="dense")for(int j=1;j<=6;j++){At(bird,at+j*.1);CameraView(bird,items);}
                At(bird,at+9);scene.Tick(bird);CameraView(bird,new RoomItem[0]);
            }
            if(!bird.Mind.Language.Valid(bird.ObservationTime)||seed!=bird.Seed||action!=bird.Action||
                goal!=bird.Target||intent!=bird.Mind.Intention||bird.VocalMotif!=0)
                throw new Exception("İkili karşılaştırma belleği veya karar değişti");
            return bird;
        }
        static void PairGapChecks(string dir){
            var bank=Enumerable.Range(0,22).Select(r=>Enumerable.Range(0,4).Select(k=>PairStimuli(r,k)).ToArray()).ToArray();
            int cases=0;
            for(int axis=0;axis<2;axis++)foreach(bool equal in new[]{true,false}){
                double clean=0;
                foreach(string mode in new[]{"clean","before","edge","gap","positive","dense","recover"}){
                    var b=GapHistory(bank,axis,equal,mode);var env=b.Mind.Language.Pairs;
                    double v=PairCue(b,"x",axis)*(equal?1:-1);
                    if(mode=="clean")clean=v;
                    bool complete=mode=="clean"||mode=="before";
                    bool withheld=mode=="edge"||mode=="gap"||mode=="dense";
                    if(env.Clock!=88||complete!=(env.Gaps==null)||clean<.65||PairCue(b,"x",1-axis)!=0||
                        (withheld?v!=0:mode=="recover"?!(v>.25&&v<clean):!Near(v,clean)))
                        throw new Exception("Eksik söz ve karşılaştırma "+axis+" / "+mode+" / "+v);
                    for(int i=0;i<4;i++){
                        var q=Learned(b,'q').PairLink.Cells[i];var y=Learned(b,'y').PairLink.Cells[i];
                        double gap=env.Gaps==null?0:env.Gaps[i];
                        if(q.Heard!=0||!Near(q.Excluded,env.Seen[i])||!Near(y.Heard,env.Seen[i])||
                           !Near(q.Accounted,gap)||!Near(y.Accounted,gap))
                            throw new Exception("Eksik kesitte duyulan veya dışlanan söz iki kez sayıldı");
                    }
                    // This class pair is new. Its first clear occurrence
                    // cannot retrospectively earn a successful forecast.
                    var link=Learned(b,'x').PairLink;
                    int channel=2*axis+(equal?1:0);
                    Func<int> trials=()=>link.Transfer==null?0:link.Transfer.Trials[channel];
                    Func<int> hits=()=>link.Transfer==null?0:link.Transfer.Correct[channel];
                    int before=trials(),correct=hits();
                    var novel=NovelComparison(0,equal?1<<axis:0);
                    FieldTrial(b,novel,"xy");
                    Array.Reverse(novel);
                    FieldTrial(b,novel,"xy");
                    if(trials()-before!=(withheld?0:1)||hits()-correct!=trials()-before||
                        !b.Mind.Language.Valid(b.ObservationTime))
                        throw new Exception("Yeni çiftte eksik ses kanıtı "+mode);
                    cases++;
                }
            }
            Check(cases==28,"28 geçmişte eksik konuşma sahte renk veya dış hat ayrımı kurmuyor, yalnız önceden oluşmuş beklenti yeni çiftte puan alıyor");
            PairGapStorage(dir,bank);
            PairGapBounds();
            TransferGapChecks(Path.Combine(dir,"yeni-ciftler"),bank);
        }
        static void PairGapStorage(string dir,RoomItem[][][] bank){
            var store=new Store(dir);var clean=GapHistory(bank,0,true,"clean");store.Save(clean);
            var doc=XDocument.Load(store.FileName);
            Check(!doc.Descendants().Attributes().Any(a=>a.Name=="Gaps"||a.Name=="Accounted")&&
                Near(PairCue(Store.Read(store.FileName),"x",0),PairCue(clean,"x",0)),
                "Eksik ses içermeyen ikili belleğin kayıt biçimi ve tahmini korunuyor");
            var b=GapHistory(bank,1,false,"recover");store.Save(b);
            var copy=Store.Read(store.FileName);var m=copy.Mind.Language;var env=m.Pairs;var gaps=env.Gaps;
            var y=Learned(copy,'y').PairLink;
            bool exact=gaps.SequenceEqual(b.Mind.Language.Pairs.Gaps)&&y.Cells.Select(c=>c.Accounted).SequenceEqual(gaps);
            foreach(var bird in new[]{b,copy})FieldTrial(bird,PairStimuli(24,0),"xy");
            Check(exact&&Near(PairCue(b,"x",1),PairCue(copy,"x",1))&&m.Valid(copy.ObservationTime),
                "Belirsiz karşılaştırmalar ve sözcüğe ait payları kayıttan sonraki ilk gözlemde korunuyor");
            double at=copy.ObservationTime;int i=Array.FindIndex(gaps,value=>value>0);
            env.Gaps=new double[3];bool bad=!m.Valid(at);env.Gaps=null;bad&=!m.Valid(at);
            env.Gaps=gaps;double g=gaps[i];gaps[i]=double.NaN;bad&=!m.Valid(at);
            gaps[i]=env.Seen[i]+1;bad&=!m.Valid(at);gaps[i]=g;
            var cell=y.Cells[i];double known=cell.Accounted;
            foreach(double n in new[]{-1,double.NaN,0,g+1}){
                cell.Accounted=n;bad&=!m.Valid(at);
            }
            cell.Accounted=known;
            Check(bad&&m.Valid(at),"Eksik dizi, ölçümü aşan veya sözcüğün bilinen payıyla çelişen belirsizlik reddediliyor");
        }
        static void PairGapBounds(){
            // Enumerate both extremes in every cell. Vary sample age,
            // excluded repetitions and the known share of partial speech.
            int count=0,supported=0;var rng=new Random(731103);
            for(int n=0;n<2048;n++){
                var env=new PairEnvironment{Clock=101,Gaps=new double[4]};
                var link=new PairAssociation{At=101-rng.Next(36)};
                var original=new double[4];var missing=new double[4];
                double keep=Math.Pow(PairEnvironment.Keep,env.Clock-link.At);
                for(int i=0;i<4;i++){
                    var c=link.Cells[i];original[i]=c.Heard=rng.Next(13);
                    c.Excluded=rng.Next(4);c.Accounted=rng.NextDouble()*(c.Heard+c.Excluded);
                    c.Variety=c.Heard*.4;missing[i]=rng.Next(5);
                    env.Gaps[i]=keep*(c.Accounted+missing[i]);
                    env.Seen[i]=keep*(c.Heard+c.Excluded+missing[i]+rng.Next(12));
                }
                var gaps=env.Gaps;
                for(int axis=0;axis<2;axis++){
                    double bounded=link.Candidate(env,axis);
                    env.Gaps=null;double lo=1,hi=-1;
                    for(int mask=0;mask<16;mask++){
                        for(int i=0;i<4;i++)link.Cells[i].Heard=original[i]+(((mask>>i)&1)==1?missing[i]:0);
                        double outcome=link.Candidate(env,axis);
                        lo=Math.Min(lo,outcome);hi=Math.Max(hi,outcome);
                    }
                    env.Gaps=gaps;
                    for(int i=0;i<4;i++)link.Cells[i].Heard=original[i];
                    if(!Near(bounded,lo>0?lo:hi<0?hi:0))throw new Exception("İkili kanıt sınırı "+n);
                    if(bounded!=0)supported++;
                    count++;
                }
            }
            Check(count==4096&&supported>0&&supported<count,"4.096 tahmin, dört hücredeki 16 olası uç durumun hepsinde korunan kanıtla aynı");
        }

        static double GuardedCue(Bird b,int axis){
            var link=Learned(b,'x').PairLink;var env=b.Mind.Language.Pairs;
            return link.Confidence(env,axis,link.Candidate(env,axis));
        }
        static void TransferGapChecks(string dir,RoomItem[][][] bank){
            int measured=0,improved=0;
            for(int axis=0;axis<2;axis++)foreach(bool equal in new[]{true,false})
            foreach(bool vary in new[]{true,false}){
                var b=GapHistory(bank,axis,equal,"recover");var memory=b.Mind.Language;
                var link=Learned(b,'x').PairLink;int bit=1<<axis,i=2*axis+(equal?1:0);
                var seed=b.Seed;var action=b.Action;var goal=b.Target;var intent=b.Mind.Intention;
                double[] savings=new double[8],squares=new double[8];
                for(int n=0;n<12;n++){
                    var env=memory.Pairs;
                    var reference=new PairEnvironment{Clock=env.Clock,Seen=env.Seen};
                    double upper=Math.Abs(link.Confidence(reference,axis,link.Candidate(reference,axis)));
                    double low=Math.Abs(GuardedCue(b,axis));
                    double forecast=PairCue(b,"xx",axis)*(equal?1:-1);
                    if(!(forecast>=low&&forecast<=upper&&low>0)||(!vary||n<3)&&forecast!=low)
                        throw new Exception("Erken veya yön değiştiren karşılaştırma tahmini");
                    if(forecast>low+.001)improved++;
                    bool other=vary&&n%2==1;
                    int slot=other?i+4:i;
                    double gain=(1-low)*(1-low)-(1-upper)*(1-upper);
                    for(int j=0;j<8;j++){
                        savings[j]=.85*savings[j]+(j==slot?gain:0);
                        squares[j]=.85*.85*squares[j]+(j==slot?gain*gain:0);
                    }
                    var pair=NovelComparison(n,(equal?bit:0)|(other?3^bit:0));
                    FieldTrial(b,pair,n%2==0?"xxy":"yx",n%3==0);
                    var fit=link.Transfer.Calibration;
                    if(fit==null||fit.Tests.Sum()!=n+1||!memory.Valid(b.ObservationTime))
                        throw new Exception("Yeni çiftin eksik ses ölçümü sayılmadı");
                    for(int j=0;j<8;j++)if(!Near(savings[j],fit.Savings[j])||!Near(squares[j],fit.Squares[j]))
                        throw new Exception("Sonucu öğrenmeden önceki iki tahminin hatası değişti");
                    measured++;
                }
                if(vary!=(link.Transfer.Calibration.Share(i)>0)||seed!=b.Seed||action!=b.Action||
                   goal!=b.Target||intent!=b.Mind.Intention||b.VocalMotif!=0)
                    throw new Exception("İkinci özellik veya karar değişti");
            }
            Check(measured==96&&improved>=24,"96 yeni çiftte güven yalnız iki özellik koşulunda da hata azaldıktan sonra artıyor, ilişki yönü korunuyor");
            TransferGapStorage(dir,bank);
        }
        static void TransferGapStorage(string dir,RoomItem[][][] bank){
            var b=GapHistory(bank,0,true,"recover");
            for(int k=0;k<8;k++)FieldTrial(b,NovelComparison(k,1+2*(k%2)),"xy");
            var transfer=Learned(b,'x').PairLink.Transfer;
            var fit=transfer.Calibration;var saved=(double[])fit.Savings.Clone();
            var squares=(double[])fit.Squares.Clone();int tests=fit.Tests.Sum();
            for(int k=0;k<6;k++)FieldTrial(b,NovelComparison(k,1).Reverse().ToArray(),"yxx",true);
            var view=b.Attention.Language;double at=b.ObservationTime+24;
            PresentField(b,NovelComparison(8,3),at-1.25);
            var turn=view.Begin(b,"d",clock:new WordClock(at,0,0,1.5));
            view.Recognized(b,turn,new[]{PartialMention(.32),TimedSymbol('x',.86,1.1)}.ToList());
            At(b,at+9);view.Tick(b);CameraView(b,new RoomItem[0]);
            Check(transfer.Trials[1]==9&&tests==8&&fit.Tests.Sum()==tests&&saved.SequenceEqual(fit.Savings)&&
                squares.SequenceEqual(fit.Squares),"Tanıdık çift ve eksik konuşma iki tahminin hata karşılaştırmasına yeni oy eklemiyor");
            var store=new Store(dir);store.Save(b);var copy=Store.Read(store.FileName);
            var doc=XDocument.Load(store.FileName);doc.Descendants("Calibration").Remove();doc.Save(store.FileName);
            var old=Store.Read(store.FileName);double v=PairCue(b,"x",0);
            Check(v>GuardedCue(b,0)&&Near(v,PairCue(copy,"x",0))&&Near(PairCue(old,"x",0),GuardedCue(b,0))&&
                Learned(old,'x').PairLink.Transfer.Calibration==null,"Kayıt sonrası ek güven korunuyor, eski kayda tahmin farkı uydurulmuyor");
            var m=b.Mind.Language;double now=b.ObservationTime;
            var counts=fit.Tests;fit.Tests=new int[7];bool bad=!m.Valid(now);fit.Tests=counts;
            int n=counts[1];counts[1]=transfer.Trials[1];bad&=!m.Valid(now);counts[1]=n;
            fit.Savings[1]=double.NaN;bad&=!m.Valid(now);fit.Savings[1]=saved[1];
            fit.Squares[1]=0;bad&=!m.Valid(now);fit.Squares[1]=squares[1];
            fit.Savings[0]=1;bad&=!m.Valid(now);fit.Savings[0]=0;
            Check(bad&&m.Valid(now),"Eksik dizi, karşılaşma sayısını aşan deneme ve olanaksız hata toplamları reddediliyor");
            foreach(var bird in new[]{b,copy,old})FieldTrial(bird,NovelComparison(9,0),"xy");
            Check(fit.Share(1)==0&&Near(PairCue(copy,"x",0),PairCue(b,"x",0))&&
                Near(PairCue(b,"x",0),PairCue(old,"x",0))&&m.Valid(b.ObservationTime),
                "Yeni çiftte ters kanıt ek güveni geri çekiyor, aynı gözlem iki kere sayılmıyor");
        }
    }
}
