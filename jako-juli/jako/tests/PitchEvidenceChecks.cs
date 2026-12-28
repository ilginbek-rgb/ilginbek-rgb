using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static byte[] MiddleLag(int period,int length=5){
            var sample=ThreeIntervals(new[]{5,length,5},0);
            for(int i=5;i<5+length;i++)sample[i*Acoustics.Stride]=(byte)period;
            return sample;
        }
        static byte[] PitchPhrase(int p,int d,int side,int width){
            var clip=ContourPhrase(p-d,p+side*d,width);
            for(int i=5+width;i<10+width;i++)clip[i*Acoustics.Stride]=(byte)(p+d);
            return clip;
        }
        static void PitchWindowChecks(){
            const int s=Acoustics.Stride;
            int tested=0;
            foreach(int adjacent in new[]{0,1,-1}){
                var m=new Motif{Template=ContourPhrase(80,0,adjacent==0?1:2)};
                int frame=adjacent<0?6:5;
                var sample=PitchPhrase(80,8,0,4);
                sample[5*s]=75;sample[7*s]=83;sample[8*s+1]=38;
                var window=new PitchWindow(m,frame,adjacent,null);
                double outer;
                if(!Near(window.Reference(sample,6*s,out outer),PitchContour.Baseline(72,88,adjacent))||!Near(outer,88.0/72))
                    throw new Exception("Uzatılan seste dış dönemler karıştı");
                Action<byte[],int> reject=(clip,at)=>{
                    double span;
                    if(window.Reference(clip,at,out span)!=0||span!=0)
                        throw new Exception("Belirsiz ses sınırından bağlam çıkarıldı");
                };
                foreach(int i in new[]{4*s,4*s+1,7*s,7*s+1,9*s,9*s+1}){
                    var broken=(byte[])sample.Clone();broken[i]=0;reject(broken,6*s);
                    if(i%s==0){broken[i]=155;reject(broken,6*s);}
                }
                var swapped=(byte[])sample.Clone();
                Array.Copy(sample,4*s+2,swapped,9*s+2,s-2);reject(swapped,6*s);
                reject(sample.Take(9*s).ToArray(),6*s);
                reject(sample.Skip(5*s).ToArray(),s);
                Array.Copy(m.Template,5*s+2,m.Template,4*s+2,s-2);
                var flat=new PitchWindow(m,frame,adjacent,sample);
                if(!Near(flat.Reference(sample,6*s,out outer),PitchContour.Reference(sample,6*s,adjacent)))
                    throw new Exception("Ayrışmayan tınıya uzama yakıştırıldı");
                tested++;
            }
            Check(tested==3,"Uzatılmış seste dış dönemler korunuyor, eksik, sessiz, çelişkili veya kopuk geçiş bağlam oluşturmuyor");
            var pair=new Motif{Template=ContourPhrase(80,0,2)};
            for(int k=2;k<s;k++)pair.Template[6*s+k]+=20;
            var ordered=new PitchWindow(pair,5,1,null);
            Func<string,double> read=parts=>{
                var sample=PitchPhrase(80,8,0,parts.Length);
                for(int i=0;i<parts.Length;i++)
                    Array.Copy(pair.Template,(parts[i]=='a'?5:6)*s+2,sample,(5+i)*s+2,s-2);
                double outer;
                return ordered.Reference(sample,6*s,out outer);
            };
            Check(read("aabb")>0&&read("abbb")>0&&read("aaab")>0&&read("bbaa")==0&&
                read("abab")==0&&read("aaaa")==0&&read("bbbb")==0,
                "İki bölümlü geçişte tını sırası korunuyor, ters, eksik veya kesintili çift kabul edilmiyor");
        }
        static void CompressedPitchChecks(){
            const int s=Acoustics.Stride;
            int local=0,broken=0,distinct=0;
            foreach(int side in new[]{1,-1}){
                var template=new Motif{Template=ContourPhrase(80,0,2)};
                var sample=PitchPhrase(80,8,-1,1);
                int frame=side>0?5:6;
                var window=new PitchWindow(template,frame,side,null);
                double outer,reference=PitchContour.Baseline(72,88,side);
                foreach(byte distant in new byte[]{0,48,74,81,92,98,144}){
                    var cue=(byte[])sample.Clone();
                    cue[(side>0?7:3)*s]=distant;
                    cue[5*s]=(byte)(side>0?84:78);
                    if(Near(window.Reference(cue,5*s,out outer),reference)&&Near(outer,88.0/72))local++;
                }
                foreach(int i in new[]{4,6})foreach(int damage in new[]{0,1,2}){
                    var cue=(byte[])sample.Clone();
                    cue[i*s+(damage==1?1:0)]=(byte)(damage==2?155:0);
                    if(window.Reference(cue,5*s,out outer)==0&&outer==0)broken++;
                }
                // A blended middle can be near both templates even when
                // the originals are too far apart to count as one sound.
                for(int k=2;k<s;k++){
                    template.Template[6*s+k]+=20;
                    sample[5*s+k]+=10;
                }
                var split=new PitchWindow(template,frame,side,sample);
                if(split.Reference(sample,5*s,out outer)==0&&outer==0)distinct++;
            }
            Check(local==14,"Kısalan sesin iki yanındaki ölçümler korunuyor, uzaktaki dönemler araya girmiyor");
            Check(broken==12&&distinct==2,"Sessizlik, eksik dönem, oktav sıçraması ve ayırt edilebilir iki tını tek kareyle birleştirilmiyor");

            var bank=new List<Motif>();
            foreach(int sign in new[]{-1,1}){
                var b=Fresh();var m=Acoustics.Hear(b,ContourPhrase(80,0,2),"oda");
                for(int i=0;i<64;i++){
                    int p=new[]{68,76,84,92}[i%4],d=i%8<4?7:-7;
                    b.Time+=12;
                    if(Acoustics.Hear(b,PitchPhrase(p,d,sign,2),"oda")!=m)throw new Exception("İşitsel iz ayrıldı");
                }
                bank.Add(m);
            }
            var output=bank.SelectMany(m=>Acoustics.Render(m)).ToArray();
            var gains=bank.SelectMany(m=>m.PitchHints.Select(h=>h.PairedContour.Transition.Gain)).ToArray();
            int found=0;
            foreach(int p in new[]{69,75,81,87})foreach(int d in new[]{-8,-5,5,8})
            foreach(int bend in new[]{0,1,2})for(int k=0;k<2;k++){
                var cue=PitchPhrase(p,d,2*k-1,1);
                cue[3*s]=(byte)(p+bend*d);cue[7*s]=(byte)(p-bend*d);
                List<Motif> tied;
                var correct=bank[k];
                double distance=Acoustics.MatchDistance(correct,cue,1);
                if(Acoustics.Closest(bank,cue,out tied)==correct&&tied==null&&
                    Near(distance,Acoustics.MatchDistance(correct,cue,distance+.001))&&
                    Acoustics.MatchDistance(correct,cue,distance*.9)>=distance*.9)found++;
            }
            Check(found==96,"96 kısa ses örneğinde komşu perdelerin yönü, daha uzaktaki değişimden ayrılıyor");
            Check(bank.All(m=>m.ValidResidual()&&m.Heard==65&&m.Attempts==0)&&
                output.SequenceEqual(bank.SelectMany(m=>Acoustics.Render(m)))&&
                gains.SequenceEqual(bank.SelectMany(m=>m.PitchHints.Select(h=>h.PairedContour.Transition.Gain))),
                "Kısa örnekleri tanımak ölçüm sayısını, geçiş güvenini ve üretilen sesi değiştirmiyor");
        }
        static void PitchTransitionChecks(string dir){
            PitchWindowChecks();
            CompressedPitchChecks();
            int transfers=0,stretches=0,frames=0;
            foreach(int width in new[]{1,2})foreach(int direction in new[]{-1,1}){
                Func<int,int,int,byte[]> code=(p,d,side)=>PitchPhrase(p,d,side,width);
                var bird=Fresh();var goal=bird.Target;var intent=bird.Mind.Intention;var action=bird.Action;
                var m=Acoustics.Hear(bird,ContourPhrase(80,0,width),"oda");
                Func<PitchEvidence,PitchContour> context=h=>h.Contour??h.PairedContour;
                Func<PitchEvidence,double> weight=h=>context(h).Transition.Weight(context(h).Mean);
                Action<int,int> train=(count,side)=>{
                    for(int i=0;i<count;i++){
                        int p=new[]{68,76,84,92}[i%4],d=i%8<4?7:-7;
                        bird.Time+=12;
                        if(Acoustics.Hear(bird,code(p,d,side),"oda")!=m||!m.ValidResidual())
                            throw new Exception("Geçiş aynı ses izinde kalmadı");
                    }
                };
                train(3,direction);
                if(m.PitchHints.Count!=width||m.PitchHints.Any(h=>weight(h)!=0))
                    throw new Exception("Perde ilişkisi kendi ilk örnekleriyle güven kazandı");
                train(64,direction);
                var sample=code(82,-9,direction);
                double baseline=Acoustics.MatchDistance(m,sample,1);
                var original=Acoustics.Render(m);
                if(m.PitchHints.Any(h=>weight(h)<.5||m.PeriodAt(h.Frame)!=0))
                    throw new Exception("Değişen komşu öğrenilemedi");
                foreach(int p in new[]{70,74,78,82,86,90})foreach(int d in new[]{-9,9}){
                    var heard=code(p,d,direction);
                    double score=Acoustics.MatchDistance(m,heard,1);
                    if(!(score<Acoustics.MatchDistance(m,code(p,d,-direction),1)&&
                        Near(Acoustics.MatchDistance(m,heard,score+.001),score)&&
                        Acoustics.MatchDistance(m,heard,score*.9)>=score*.9))
                        throw new Exception("Yeni yükseklikte perde yönü ayrışmadı");
                    transfers++;
                    foreach(int stretch in new[]{1,2,4,6}){
                        int length=width+stretch;
                        var longer=PitchPhrase(p,d,direction,length);
                        var rival=PitchPhrase(p,d,-direction,length);
                        foreach(var h in m.PitchHints){
                            double expected=new PitchPrediction(m,h).Cost(.13,heard,h.Frame*Acoustics.Stride);
                            var prediction=new PitchPrediction(m,h,longer);
                            for(int j=5;j<5+length;j++){
                                if(!Near(prediction.Cost(.13,longer,j*Acoustics.Stride),expected))
                                    throw new Exception("Aynı tınının uzaması perde kestirimini değiştirdi");
                                frames++;
                            }
                        }
                        double distance=Acoustics.MatchDistance(m,longer,1);
                        if(!(distance<Acoustics.MatchDistance(m,rival,1)&&
                            Near(Acoustics.MatchDistance(m,longer,distance+.001),distance)&&
                            Acoustics.MatchDistance(m,longer,distance*.9)>=distance*.9))
                            throw new Exception("Uzatılmış geçişin yönü veya erken kesme sınırı değişti");
                        stretches++;
                    }
                }
                if(!original.SequenceEqual(Acoustics.Render(m))||m.PitchHints.Any(h=>m.PeriodAt(h.Frame)!=0))
                    throw new Exception("Uzatılmış sesi tanıma üretim izini değiştirdi");
                var store=new Store(dir);store.Save(bird);
                var saved=Store.Read(store.FileName).Sounds.Single();var doc=XDocument.Load(store.FileName);
                doc.Descendants("PitchHints").Descendants("Transition").Remove();doc.Save(store.FileName);
                var old=Store.Read(store.FileName).Sounds.Single();
                if(!saved.ValidResidual()||!old.ValidResidual()||Acoustics.MatchDistance(saved,sample,1)!=baseline||
                    old.PitchHints.Any(h=>context(h).Transition!=null)||Acoustics.MatchDistance(old,sample,1)<=baseline||
                    !original.SequenceEqual(Acoustics.Render(old)))throw new Exception("Geçiş belleği kayıt sınırı");
                var transition=context(saved.PitchHints[0]).Transition;
                double covariance=transition.Covariance;transition.Covariance=1;
                if(saved.ValidResidual())throw new Exception("Tutarsız geçiş kabul edildi");
                transition.Covariance=covariance;transition.Error=double.NaN;
                if(saved.ValidResidual())throw new Exception("Bozuk geçiş hatası kabul edildi");
                var previous=m.PitchHints.Select(h=>context(h).Transition.Gain).ToArray();
                double at=bird.ObservationTime;
                for(int j=1;j<=90;j++){
                    At(bird,at+.1*j);Acoustics.Hear(bird,code(80,8,-direction),"oda");
                }
                if(!previous.SequenceEqual(m.PitchHints.Select(h=>context(h).Transition.Gain)))
                    throw new Exception("Yinelenen duyum güveni değiştirdi");
                train(64,-direction);
                if(Acoustics.MatchDistance(m,sample,1)<=Acoustics.MatchDistance(m,code(82,-9,-direction),1))
                    throw new Exception("İlişki tersine döndüğünde eski bağlantı kaldı");
                for(int j=0;j<32;j++){
                    bird.Time+=12;Acoustics.Hear(bird,(byte[])m.Template.Clone(),"oda");
                }
                if(m.PitchHints.Any(h=>weight(h)!=0)||bird.Action!=action||bird.Target!=goal||
                    bird.Mind.Intention!=intent||m.Attempts!=0)throw new Exception("Geçişte kanıt ve karar sınırı");
            }
            Check(transfers==48,"48 yeni perde geçişinde komşu etkisi ayırt ediliyor, ilişki tersine dönebiliyor ve kanıt kaybolunca sönüyor");
            Check(stretches==192&&frames==1416,"192 uzatılmış geçiş ayırt ediliyor, 1.416 karede kısa sesle aynı perde maliyeti korunuyor");
            int neutral=0;
            foreach(int width in new[]{1,2})foreach(string mode in new[]{"fixed","flat","independent","missing"}){
                var b=Fresh();var rng=new Random(7109);
                var m=Acoustics.Hear(b,ContourPhrase(80,0,width),"oda");
                for(int n=0;n<64;n++){
                    int p=rng.Next(66,95),delta=mode=="flat"?0:rng.Next(-10,11);
                    int middle=mode=="fixed"?80:mode=="independent"?rng.Next(56,105):p-delta;
                    var clip=ContourPhrase(p-delta,middle,width);
                    for(int j=5+width;j<10+width;j++)clip[j*Acoustics.Stride]=(byte)(p+delta);
                    if(mode=="missing")clip[4*Acoustics.Stride]=0;
                    b.Time+=12;
                    if(Acoustics.Hear(b,clip,"oda")!=m)throw new Exception("Kontrol sesi ayrıldı");
                }
                foreach(var h in m.PitchHints){
                    var c=h.Contour??h.PairedContour;
                    if(c!=null&&c.Transition!=null&&c.Transition.Weight(c.Mean)>0)
                        throw new Exception("Dayanaksız perde geçişi · "+mode);
                }
                neutral++;
            }
            Check(neutral==8,"Sabit hedef, eşit veya eksik komşu ve bağımsız dönemlerde geçiş güveni oluşmuyor");
        }
        static void PitchEvidenceChecks(string dir){
            PitchTransitionChecks(Path.Combine(dir,"perde-gecisi"));
            var b=Fresh();var unknown=MiddleLag(0);var voiced=MiddleLag(64);
            var goal=b.Target;var intent=b.Mind.Intention;var action=b.Action;
            var m=Acoustics.Hear(b,unknown,"ilk");
            double first=b.ObservationTime;
            Action<double,byte[]> hear=(time,code)=>{
                At(b,first+time);
                if(Acoustics.Hear(b,code,"ilk")!=m)throw new Exception("Dönem ölçümü aynı izden koptu");
            };
            double raw=Acoustics.MatchDistance(m,voiced,1);
            for(int i=1;i<200;i++)hear(i*.05,voiced);
            bool none=!m.ShouldSerializePitchHints();
            hear(10,voiced);
            for(int i=1;i<200;i++)hear(10+i*.05,voiced);
            Check(none&&m.PitchHints.Count==5&&m.PitchHints.All(h=>h.Last==first+10&&h.Checks==0&&h.Confidence==0)&&
                Near(Acoustics.MatchDistance(m,voiced,1),raw),
                "Bir geçerli perde adayı ve iki kısa tekrar dizisi henüz tanıma avantajı vermiyor");
            hear(20,voiced);
            Check(m.PitchHints.All(h=>h.Checks==1&&h.Agreement==1&&h.Confidence==0)&&m.ValidResidual(),
                "İlk bağımsız dönem önceki adayı bir kez sınayıp yeni duyuma kendi puanını vermiyor");
            for(int i=3;i<=32;i++)hear(i*10,voiced);
            double close=Acoustics.MatchDistance(m,voiced,1);
            var another=MiddleLag(128);
            var plain=new Motif{Number=m.Number,Template=(byte[])unknown.Clone()};
            Check(close<raw*.15&&Near(Acoustics.MatchDistance(m,voiced,close*2),close)&&
                Acoustics.MatchDistance(m,voiced,close*.5)>=close*.5&&Near(Acoustics.MatchDistance(m,another,1),raw)&&
                Near(Acoustics.MatchDistance(m,unknown,1),0)&&m.Template.SequenceEqual(unknown)&&
                Acoustics.Render(m).SequenceEqual(Acoustics.Render(plain))&&action==b.Action&&goal==b.Target&&
                intent==b.Mind.Intention&&m.Attempts==0,
                "Beklenti yalnız uyumlu perdeye yardım ediyor, duyulan örnek, ses üretimi, hedef ve niyet korunuyor");

            var store=new Store(dir);store.Save(b);var copy=Store.Read(store.FileName);
            var restored=copy.Sounds.Single();
            Check(restored.PitchHints.Count==5&&Near(Acoustics.MatchDistance(restored,voiced,1),close)&&
                restored.PitchHints.Zip(m.PitchHints,(x,y)=>x.Frame==y.Frame&&x.Last==y.Last&&x.Confidence==y.Confidence).All(v=>v),
                "Ölçülemeyen perdenin daha sonra kazanılan kanıtı ve öğrenme saati kayıttan korunuyor");
            var hint=restored.PitchHints[0];int frame=hint.Frame;
            hint.Frame=restored.PitchHints[1].Frame;bool invalid=!restored.ValidResidual();
            hint.Frame=0;invalid&=!restored.ValidResidual();hint.Frame=frame;
            double saved=hint.Last;hint.Last=restored.Last+1;invalid&=!restored.ValidResidual();hint.Last=saved;
            hint.Second=double.NaN;invalid&=!restored.ValidResidual();
            restored.PitchHints=null;store.Save(copy);
            Check(invalid&&!File.ReadAllText(store.FileName).Contains("PitchHints")&&
                Near(Acoustics.MatchDistance(Store.Read(store.FileName).Sounds.Single(),voiced,1),raw),
                "Yinelenen, ölçülmüş veya geçersiz dönem ipuçları reddediliyor, eski kayıt kendi uzaklığını koruyor");
            for(int i=33;i<=52;i++)hear(10*i,unknown);
            Check(m.PitchHints.All(h=>h.Confidence==0)&&Near(Acoustics.MatchDistance(m,voiced,1),raw),
                "Arka arkaya perdesiz duyumlar önceki beklentinin etkisini söndürüyor");
            for(int i=53;i<=92;i++)hear(10*i,another);
            Check(m.PitchHints.All(h=>h.Period==128&&h.Confidence>.6)&&
                Near(Acoustics.MatchDistance(m,voiced,1),raw)&&Acoustics.MatchDistance(m,another,1)<.4*raw,
                "Yeni bir dönemin tutarlı tekrarları eski adayın yerine ayrı kanıtla geçebiliyor");
            PitchAmbiguity();
            RecoverMaskedIntervals();
            RelativePitchChecks(Path.Combine(dir,"goreli-perde"));
            PairedPitchChecks(Path.Combine(dir,"ikili-perde"));
            SyntheticContourChecks();
        }
        static byte[] PitchRamp(int left,int right,int direction){
            var clip=ContourPhrase(left,0,2);
            for(int j=7;j<12;j++)clip[j*Acoustics.Stride]=(byte)right;
            for(int i=1;i<=2;i++){
                double baseline=Math.Exp(((3-i)*Math.Log(left)+i*Math.Log(right))/3);
                clip[(4+i)*Acoustics.Stride]=(byte)Math.Round(baseline*(1+(i==1?direction:-direction)*.125));
            }
            return clip;
        }
        static void PairedPitchChecks(string dir){
            int stride=Acoustics.Stride;int[] heard={64,96,72,88};
            int transfers=0;
            foreach(int sign in new[]{1,-1}){
                var b=Fresh();var goal=b.Target;var action=b.Action;var intention=b.Mind.Intention;
                var m=Acoustics.Hear(b,ContourPhrase(80,0,2),"oda");
                for(int i=0;i<64;i++){
                    b.Time+=12;int p=heard[i%4],d=i%8>=4?6:-6;
                    if(Acoustics.Hear(b,PitchRamp(p-d,p+d,sign),"oda")!=m||!m.ValidResidual())
                        throw new Exception("Eğimli ses dizisi ilk izden ayrıldı");
                }
                if(m.PitchHints.Count!=2||m.PitchHints.Any(h=>h.Contour!=null||h.PairedContour==null||
                    h.PairedContour.Confidence<.65||m.PeriodAt(h.Frame)!=0)||b.Target!=goal||b.Action!=action||
                    b.Mind.Intention!=intention||m.Attempts!=0)throw new Exception("İki belirsiz aralıkta öğrenme sınırı");
                foreach(int novel in new[]{68,76,84,92})foreach(int d in new[]{-8,8}){
                    var matched=PitchRamp(novel-d,novel+d,sign);
                    double score=Acoustics.MatchDistance(m,matched,1);
                    double flat=Acoustics.MatchDistance(m,PitchRamp(novel-d,novel+d,0),1);
                    double opposite=Acoustics.MatchDistance(m,PitchRamp(novel-d,novel+d,-sign),1);
                    if(!(score<flat&&flat<opposite&&Near(score,Acoustics.MatchDistance(m,matched,score+.001))&&
                        Acoustics.MatchDistance(m,matched,score*.5)>=score*.5))
                        throw new Exception("İki aralığın perde yönü yeni seste kayboldu");
                    transfers++;
                }
                if(sign<0)continue;
                var sample=PitchRamp(72,88,sign);double expected=Acoustics.MatchDistance(m,sample,1);
                var store=new Store(dir);store.Save(b);var copy=Store.Read(store.FileName).Sounds.Single();
                var xml=XDocument.Load(store.FileName);
                xml.Descendants("PairedContour").Remove();xml.Save(store.FileName);
                var old=Store.Read(store.FileName).Sounds.Single();
                Check(copy.ValidResidual()&&old.ValidResidual()&&Acoustics.MatchDistance(copy,sample,1)==expected&&
                    Acoustics.MatchDistance(old,sample,1)>expected&&Acoustics.Render(copy).SequenceEqual(Acoustics.Render(old)),
                    "İkili perde ilişkisi kayıttan dönüyor, eski iz ve üretilen ses korunuyor");
                var hint=copy.PitchHints[0];var link=hint.PairedContour;
                hint.Contour=link;bool invalid=!copy.ValidResidual();hint.Contour=null;
                copy.Template[4*stride]=0;invalid&=!copy.ValidResidual();
                copy.Template[4*stride]=m.Template[4*stride];link.Variance=double.NaN;
                Check(invalid&&!copy.ValidResidual(),"Çift kayıt, kayıp dış komşu ve bozuk perde saçılımı reddediliyor");
                double at=b.ObservationTime;
                for(int i=1;i<=95;i++){
                    At(b,at+.1*i);Acoustics.Hear(b,sample,"oda");
                }
                Check(m.PitchHints.All(h=>h.Last==at&&h.PairedContour.Checks==h.Checks),
                    "Aynı işitsel kanıt aralığındaki 95 tekrar iki perde adayını yeniden puanlamıyor");
                for(int i=0;i<32;i++){
                    b.Time+=12;Acoustics.Hear(b,(byte[])m.Template.Clone(),"oda");
                }
                Check(m.PitchHints.All(h=>h.PairedContour.Confidence==0),
                    "Ölçülebilir dış komşular arasında perdesiz tekrarlanan ilk ses göreli güveni söndürüyor");
            }
            Check(transfers==16,"İki örtülü aralığın sırası 16 yeni yükselen ve alçalan örnekte düz ve ters örüntüden ayrılıyor");
            foreach(string cause in new[]{"kısa","uzun","üçlü","sabit","zıt","eksik","oktav","sessiz"}){
                var b=Fresh();var m=Acoustics.Hear(b,ContourPhrase(80,0,cause=="üçlü"?3:2),"oda");
                for(int i=0;i<64;i++){
                    b.Time+=12;int p=heard[i%4];
                    int width=cause=="kısa"?1:cause=="uzun"||cause=="üçlü"?3:2;
                    var clip=ContourPhrase(p,cause=="sabit"?80:cause=="zıt"?160-p:p*7/8,width);
                    if(cause=="eksik")clip[4*stride]=0;
                    if(cause=="oktav")clip[7*stride]=160;
                    if(cause=="sessiz")clip[5*stride+1]=0;
                    if(Acoustics.Hear(b,clip,"oda")!=m)throw new Exception("Kontrol sesi ayrıldı");
                }
                bool direct=cause=="sabit"||cause=="zıt";
                if(!m.ValidResidual()||m.PitchHints.Any(h=>direct?h.PairedContour==null||h.PairedContour.Confidence>0:
                    h.PairedContour!=null))throw new Exception("Dayanaksız ikili perde bilgisi · "+cause);
            }
            Check(true,"Uzatma, sıkışma, üçlü boşluk, sabit veya ters değişim ve eksik komşu ikili güven kazandırmıyor");
        }
        static byte[] ContourTone(int period,double factor,int seed){
            var rng=new Random(seed);double phase=2*Math.PI*rng.NextDouble();
            var pcm=new short[15*Acoustics.Hop];
            for(int i=0;i<pcm.Length;i++){
                bool middle=i/Acoustics.Hop==7;
                double lag=middle&&factor>0?Math.Round(factor*period):period;
                phase+=2*Math.PI/lag;
                double wave=Math.Sin(phase)+.19*Math.Sin(2*phase+.21)+(middle?.46:.02)*Math.Sin(5*phase);
                pcm[i]=(short)Math.Round(middle&&factor==0?rng.Next(-5700,5700):
                    (middle?3600:5400)*(wave+.009*(rng.NextDouble()-.5)));
            }
            return Acoustics.Encode(pcm);
        }
        static void SyntheticContourChecks(){
            double assisted=0,absolute=0;
            foreach(double factor in new[]{.875,1.125}){
                var b=Fresh();var m=Acoustics.Hear(b,ContourTone(80,0,412909),"oda");
                int[] training={72,88,76,84};
                for(int i=0;i<48;i++){
                    b.Time+=12;
                    if(Acoustics.Hear(b,ContourTone(training[i%4],factor,246017+871*i),"oda")!=m)
                        throw new Exception("Yapay ton hedef izden ayrıldı");
                }
                var h=m.PitchHints.Single();var link=h.Contour;
                if(h.Frame!=7||link==null||link.Confidence<.5||m.PeriodAt(7)!=0||!m.ValidResidual())
                    throw new Exception("Tek gürültülü aralıkta göreli perde öğrenilemedi");
                foreach(int novel in new[]{70,74,78,82,86,90}){
                    var probe=ContourTone(novel,factor,621307+173*novel);
                    assisted+=Acoustics.MatchDistance(m,probe,1);
                    h.Contour=null;
                    absolute+=Acoustics.MatchDistance(m,probe,1);
                    h.Contour=link;
                }
            }
            Check(assisted<absolute,"Gürültüyle örtülü tek aralıktan sonra 12 yeni yapay tonda göreli perde ortalama eşleşme hatasını azaltıyor");
        }
        static byte[] ContourPhrase(int flank,int middle,int width=1){
            var sample=MiddleLag(middle,width);
            for(int i=0;i<10+width;i++)if(i<5||i>=5+width)sample[i*Acoustics.Stride]=(byte)flank;
            return sample;
        }
        static void RelativePitchChecks(string dir){
            int[] heard={64,96,72,88};
            var clock=Fresh();var onset=Acoustics.Hear(clock,ContourPhrase(80,0),"oda");
            double first=clock.ObservationTime;
            for(int i=1;i<200;i++){
                At(clock,first+i*.1);
                Acoustics.Hear(clock,ContourPhrase(80,70),"oda");
            }
            var cue=onset.PitchHints.Single();
            Check(cue.Last==first+10&&cue.Contour!=null&&cue.Contour.Checks==0&&cue.Contour.Confidence==0,
                "Tek kanıt aralığına düşen sık tekrarlar göreli perde bağlantısını doğrulamıyor");
            int transfers=0;
            foreach(int factor in new[]{7,9}){
                var b=Fresh();var goal=b.Target;var action=b.Action;var intention=b.Mind.Intention;
                var m=Acoustics.Hear(b,ContourPhrase(80,0),"oda");
                for(int i=0;i<64;i++){
                    b.Time+=12;int p=heard[i%4];
                    if(Acoustics.Hear(b,ContourPhrase(p,p*factor/8),"oda")!=m)throw new Exception("Perde izi ayrıldı");
                }
                var h=m.PitchHints.Single();var link=h.Contour;
                if(link==null||link.Confidence<.65||!Near(Math.Pow(2,link.Offset),factor/8.0)||h.Confidence>0)
                    throw new Exception("Göreli dönem öğrenilemedi");
                foreach(int novel in new[]{68,76,84,92}){
                    var matched=ContourPhrase(novel,(int)Math.Round(novel*factor/8.0));
                    var flat=ContourPhrase(novel,novel);
                    var contrary=ContourPhrase(novel,(int)Math.Round(novel*(16-factor)/8.0));
                    double d=Acoustics.MatchDistance(m,matched,1);
                    if(!(d<Acoustics.MatchDistance(m,flat,1)&&d<Acoustics.MatchDistance(m,contrary,1)&&
                        Near(d,Acoustics.MatchDistance(m,matched,d+.001))&&Acoustics.MatchDistance(m,matched,d*.5)>=d*.5))
                        throw new Exception("Yeni döneme aktarım başarısız");
                    transfers++;
                }
                if(factor==9)continue;
                var probe=ContourPhrase(76,67);
                var before=Acoustics.Render(m);double cost=Acoustics.MatchDistance(m,probe,1);
                var store=new Store(dir);store.Save(b);var restored=Store.Read(store.FileName);
                var saved=restored.Sounds.Single();var hint=saved.PitchHints.Single();var learned=hint.Contour;
                Check(saved.ValidResidual()&&Near(learned.Confidence,link.Confidence)&&
                    Near(cost,Acoustics.MatchDistance(saved,probe,1))&&saved.PeriodAt(5)==0&&
                    b.Action==action&&b.Target==goal&&b.Mind.Intention==intention&&m.Attempts==0,
                    "Öğrenilen ilişki ve ilk ölçüm kayıtta ayrı kalıyor, hedef veya eylem değişmiyor");
                double count=learned.Checks;learned.Checks=hint.Checks+1;
                bool invalid=!saved.ValidResidual();learned.Checks=count;
                double moment=learned.GainSecond;learned.GainSecond=0;
                invalid&=!saved.ValidResidual();learned.GainSecond=moment;
                double mean=learned.Mean;learned.Mean=double.NaN;invalid&=!saved.ValidResidual();learned.Mean=mean;
                hint.Contour=null;store.Save(restored);
                var legacy=Store.Read(store.FileName).Sounds.Single();
                Check(invalid&&legacy.PitchHints.Single().Contour==null&&Acoustics.MatchDistance(legacy,probe,1)>cost&&
                    Acoustics.Render(legacy).SequenceEqual(before),
                    "Bozuk göreli kanıt reddediliyor, önceki kayıt ve üretilen ses korunuyor");
                var prediction=new PitchPrediction(m,h);
                int center=5*Acoustics.Stride;
                foreach(int shift in new[]{-1,1})foreach(int fault in new[]{0,1,2}){
                    var broken=(byte[])probe.Clone();
                    broken[center+shift*Acoustics.Stride+(fault==1?1:0)]=(byte)(fault==2?152:0);
                    if(!Near(prediction.Cost(.13,broken,center),.13))throw new Exception("Eksik komşu perdeye karıştı");
                }
                Check(PitchContour.Reference(probe,0)==0&&PitchContour.Reference(probe,probe.Length-Acoustics.Stride)==0&&
                    link.Support(140)<link.Support(80),
                    "Açık uç, sessizlik, ölçülemeyen komşu ve oktav sıçraması eksik perdeyi tamamlamıyor");
                for(int i=0;i<36;i++){
                    b.Time+=12;int p=heard[i%4];
                    Acoustics.Hear(b,ContourPhrase(p,80),"oda");
                }
                Check(link.Confidence==0&&h.Confidence>.65,
                    "Komşularla ilişkisi kopan sabit dönem yeniden mutlak perdeyle tanınıyor");
            }
            Check(transfers==8,"İki farklı perde ilişkisi dört yeni ses yüksekliğinde düz ve ters örüntüden ayrılıyor");
            foreach(int mode in new[]{0,1,2,3}){
                var b=Fresh();var m=Acoustics.Hear(b,ContourPhrase(80,0),"oda");
                for(int i=0;i<72;i++){
                    int p=mode==0?80:heard[i%4];b.Time+=12;
                    Acoustics.Hear(b,ContourPhrase(p,mode==1?80:mode==2?160-p:p,mode==3?2:1),"oda");
                }
                var contour=m.PitchHints.Single().Contour;
                if(mode==3?contour!=null:contour==null||contour.Confidence!=0)
                    throw new Exception("Dayanaksız göreli dönem "+mode);
            }
            Check(true,"Sabit çevre, sabit hedef, ters değişim ve uzatılan tek ölçüm göreli bağlantı kazanmıyor");
        }
        static void PitchAmbiguity(){
            foreach(int mode in new[]{0,1,2}){
                var b=Fresh();var m=Acoustics.Hear(b,MiddleLag(0),"oda");
                var random=new Random(616);
                for(int n=0;n<64;n++){
                    b.Time+=11;
                    int period=mode==0?(n%2==0?64:128):mode==1?(n%2==0?0:64):random.Next(30,180);
                    if(Acoustics.Hear(b,MiddleLag(period),"oda")!=m||m.ShouldSerializePitchHints()&&m.PitchHints.Any(h=>h.Confidence>0))
                        throw new Exception("Çelişkili dönem güven kazandı");
                }
            }
            Check(true,"Oktavı değişen, aralıklı ve rastgele dönemli üç dizide güvenilir perde beklentisi oluşmuyor");
            var stable=Fresh();var longSound=Fresh();
            var first=Acoustics.Hear(stable,MiddleLag(0),"oda");
            var second=Acoustics.Hear(longSound,MiddleLag(0),"oda");
            for(int i=0;i<24;i++){
                stable.Time+=12;longSound.Time+=12;
                Acoustics.Hear(stable,MiddleLag(64),"oda");Acoustics.Hear(longSound,MiddleLag(64,8),"oda");
            }
            Check(first.PitchHints.Count==5&&second.PitchHints.Count==5&&first.PitchHints.Zip(second.PitchHints,
                (x,y)=>x.Frame==y.Frame&&x.Period==y.Period&&x.Checks==y.Checks&&x.Confidence==y.Confidence).All(v=>v),
                "Uzayan tek bölümde aynı bellek aralığına hizalanan ölçümler tek oy veriyor");
        }
        static void RecoverMaskedIntervals(){
            int hop=Acoustics.Hop;double before=0,after=0;int cases=0;
            foreach(int p in new[]{45,61,64,80,109,128}){
                var rng=new Random(836);
                var pcm=Enumerable.Range(0,16*hop).Select(i=>(short)Math.Round(4800*Math.Sin(2*Math.PI*i/p))).ToArray();
                var clean=Acoustics.Encode(pcm);
                for(int i=6*hop;i<8*hop;i++)pcm[i]=(short)rng.Next(-5300,5300);
                var masked=Acoustics.Encode(pcm);var b=Fresh();var m=Acoustics.Hear(b,masked,"oda");
                for(int i=0;i<32;i++){
                    b.Time+=34;
                    if(Acoustics.Hear(b,clean,"oda")!=m)throw new Exception("Yapay ton tanınmadı");
                }
                if(m.PitchHints.Count!=2||m.PitchHints.Any(h=>h.Period!=p||m.PeriodAt(h.Frame)!=0||h.Confidence<.8))
                    throw new Exception("Maskeli pencere ayrı tutulmadı");
                double fitted=Acoustics.MatchDistance(m,clean,1);
                var hints=m.PitchHints;m.PitchHints=null;
                double prior=Acoustics.MatchDistance(m,clean,1);m.PitchHints=hints;
                if(!(fitted<.15*prior))throw new Exception("Maskeli dönem öğrenilemedi");
                cases++;before+=prior;after+=fitted;
            }
            Console.WriteLine("    Maskeli dönem · {0} ton · ipucusuz {1:F6} · ipucuyla {2:F6}",cases,before/cases,after/cases);
            Check(cases==6,"İki gürültülü aralıktan sonra altı yapay tonun temiz örnekleriyle işitsel eşleşme iyileşiyor");
        }
    }
}
