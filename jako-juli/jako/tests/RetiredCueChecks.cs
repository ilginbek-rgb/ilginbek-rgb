using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Bird CueTrialBird(int id,int shift,out Person p){
            var b=Fresh();p=SpeakerOwner(b);var s=b.Attention.Speaker;var v=SpeechAxis(0);
            foreach(int at in new[]{45,80,115})p.Speaker.Learn(v,at,1);
            s.Receive(b,ReplayCue(b,420,id,shift),v,true);
            VisibleAfterCue(b,p,BandTest(1),420);
            if(p.Speaker.Recalls!=1||p.Engram.Tests!=1)throw new Exception("Ses ve yüz sınaması kurulamadı");
            return b;
        }
        static void RetiredCueChecks(){
            int repeats=0,different=0,expired=0;
            foreach(int lag in new[]{9,15,35,60,61})foreach(bool other in new[]{false,true})
            for(int j=0;j<18;j++)foreach(int shift in new[]{0,320,943}){
                int id=997+19*j;Person p;var b=CueTrialBird(id,shift,out p);
                var s=b.Attention.Speaker;var mean=p.Speaker.ProtectedMean;var seed=b.Seed;var action=b.Action;
                var clip=VariedUtterance(b,p,420+lag,other?id+1:id,false,false,j%2==0?.65:1);
                if(clip==null||!clip.Distinct)throw new Exception("Bağımsız görünür ses eksik");
                // Freeze the comparison at capture, even if the decoder
                // finishes beyond the lifetime of the temporary code.
                if(lag==60)At(b,482.5);
                s.Receive(b,clip,SpeechAxis(0),true);s.Receive(b,clip,SpeechAxis(0),true);
                bool blocked=!other&&lag<=60;
                if(s.Flow[VoiceResult.Repeat]!=(blocked?1:0)||p.Speaker.Encounters!=(blocked?3:4)||
                    (mean==p.Speaker.ProtectedMean)!=blocked||p.Speaker.Checks!=0||p.Speaker.Recalls!=1||
                    s.Flow.Waiting!=0||s.Flow.Started!=Ended(s.Flow)||b.Action!=action||seed!=b.Seed)
                    throw new Exception("Geç ipucu tekrarı "+id+" / "+shift+" / "+lag+" / "+other);
                if(blocked)repeats++;else if(other)different++;else expired++;
            }
            Check(repeats==216&&different==270&&expired==54,
                "216 geç ipucu tekrarı eğitime girmiyor, 270 farklı ses ve süre dışındaki 54 kontrol korunuyor");
            CueSessionBoundaries();
            CueMarkControls();
            CueMarkContrasts();
        }

        static void CueSessionBoundaries(){
            var v=SpeechAxis(0);
            foreach(string mode in new[]{"clear","sleep","pause","speaker","face","profile","removed","locked","rollback"}){
                Person p;var b=CueTrialBird(1081,0,out p);var s=b.Attention.Speaker;
                switch(mode){
                    case "clear":s.Clear();break;
                    case "sleep":b.Action=Act.Uyuyor;s.Expire(b);b.Action=Act.Bakiniyor;break;
                    case "pause":b.Paused=true;s.Expire(b);b.Paused=false;break;
                    case "speaker":s.Enabled=false;s.Enabled=true;break;
                    case "face":b.Attention.Recall.Enabled=false;b.Attention.Recall.Enabled=true;break;
                    case "profile":p.Owner=false;s.Expire(b);p.Owner=true;break;
                    case "removed":b.People.Remove(p);s.Expire(b);b.People.Add(p);break;
                    case "locked":p.Speaker.Lock();s.Expire(b);p.Speaker.Unlock();break;
                    case "rollback":At(b,400);s.Expire(b);break;
                }
                s.Receive(b,VariedUtterance(b,p,440,1081,false),v,true);
                if(p.Speaker.Encounters!=4||s.Flow.Waiting!=0||s.Flow[VoiceResult.Repeat]!=0)
                    throw new Exception("İpucu yeni oturuma taşındı "+mode);
            }
            Person owner;var bird=CueTrialBird(1081,0,out owner);var binding=bird.Attention.Speaker;
            binding.Receive(bird,VariedUtterance(bird,owner,455,1081,false),v,true);
            binding.Receive(bird,VariedUtterance(bird,owner,481,1081,false),v,true);
            Check(binding.Flow[VoiceResult.Repeat]==1&&owner.Speaker.Encounters==4&&owner.Speaker.Last==481,
                "Dokuz oturum sınırında ipucu izi siliniyor ve görünür kopya eski süreyi yenilemiyor");
            bird=CueTrialBird(1081,0,out owner);binding=bird.Attention.Speaker;
            binding.Receive(bird,ReplayCue(bird,440,109),v,true);
            VisibleAfterCue(bird,owner,BandTest(1),440);
            binding.Receive(bird,VariedUtterance(bird,owner,445,1081,false),v,true);
            bool held=owner.Speaker.Recalls==2&&owner.Speaker.Checks==0&&binding.Flow[VoiceResult.Repeat]==1;
            binding.Receive(bird,VariedUtterance(bird,owner,448,93,false,length:10),v,true);
            Check(held&&owner.Speaker.Checks==1&&owner.Speaker.Encounters==3&&binding.Flow.Waiting==0,
                "Eski ipucu yeni bir sesin doğrulaması olamıyor, ayrı sınama yine yapılabiliyor");
            bird=CueTrialBird(1081,0,out owner);binding=bird.Attention.Speaker;
            binding.Receive(bird,ReplayCue(bird,440,1081),v,true);
            Check(owner.Speaker.Recalls==2&&owner.Speaker.Encounters==3&&bird.Attention.Recall.Anticipation(440)>.12,
                "Aynı ses görünmeyen yüzü yeniden hatırlatabiliyor, yeni eğitim oyu almıyor");
        }

        static void CueMarkControls(){
            int repeats=0,near=0,carrier=0,total=0;
            for(int j=0;j<256;j++){
                var rng=new Random(4763*(997+19*j)+349);var z=new Random(479831+67*j);
                var x=new double[13];var y=new double[13];
                for(int i=0;i<x.Length;i++){
                    x[i]=.1+.8*rng.NextDouble();y[i]=(x[i]>.5?.56:.1)+.34*z.NextDouble();
                }
                var pcm=EdgeEnvelope(x);
                var quiet=VoiceReplay.Describe(pcm.Select(s=>(short)(s*.65)).ToArray());
                var similar=VoiceReplay.Describe(EdgeEnvelope(y));
                var other=VoiceReplay.Describe(pcm.Select((s,i)=>(short)(((i/3)%2==0?1:-1)*Math.Abs((int)(s*.65)))).ToArray());
                foreach(int shift in new[]{0,320,943,1280,1600}){
                    var source=new short[pcm.Length];Array.Copy(pcm,0,source,shift,source.Length-shift);
                    var detail=VoiceReplay.Describe(source);
                    var mark=new VoiceReplay.CueMark(detail);
                    VoiceReplay.Erase(ref detail);
                    if(mark.Matches(quiet))repeats++;
                    if(mark.Matches(similar))near++;
                    if(mark.Matches(other))carrier++;
                    total++;
                }
            }
            Console.WriteLine("    Gecikmiş ipucu · tekrar {0}/{1}, yakın ritim {2}, ayrı taşıyıcı {3}",repeats,total,near,carrier);
            Check(total==1280&&repeats>=1270&&near==0&&carrier==0&&
                !new VoiceReplay.CueMark(null).Usable&&!new VoiceReplay.CueMark(new byte[598]).Usable,
                "Kısılmış ve kaymış tekrarlar ayrılıyor, yakın 1280 ritim ve 1280 farklı taşıyıcı korunuyor");
        }

        static void CueMarkContrasts(){
            var random=new Random(309871);int found=0,similar=0,inverted=0;
            for(int j=0;j<1024;j++){
                var x=new double[13];var y=new double[13];var z=new double[13];
                for(int i=0;i<13;i++){
                    x[i]=.1+.8*random.NextDouble();y[i]=(x[i]>.5?.56:.1)+.34*random.NextDouble();z[i]=x[i];
                }
                int bin=random.Next(1,12);z[bin]=z[bin]>.5?.08:.92;
                int shift=random.Next(0,1921);var cue=EdgeEnvelope(x);double gain=.4+.59*random.NextDouble();
                var quiet=VoiceReplay.Describe(cue.Select(s=>(short)(s*gain)).ToArray());
                Array.Copy(cue,0,cue,shift,cue.Length-shift);Array.Clear(cue,0,shift);
                var shape=VoiceReplay.Describe(cue);var mark=new VoiceReplay.CueMark(shape);
                if(!mark.Matches(shape))throw new Exception("İpucu kendi biçimini kaybetti");
                if(mark.Matches(quiet))found++;
                if(mark.Matches(VoiceReplay.Describe(EdgeEnvelope(y))))similar++;
                if(mark.Matches(VoiceReplay.Describe(EdgeEnvelope(z))))inverted++;
            }
            Console.WriteLine("    Yeni ipuçları · tekrar {0}/1024, yakın ritim {1}, ters hece {2}",found,similar,inverted);
            Check(found>=1000&&similar<=4&&inverted<=6,
                "Rastgele ses kayması ve şiddetinde tekrar duyarlılığı ile iki tür yanlış eşleşme birlikte sınırlı");
        }
    }
}
