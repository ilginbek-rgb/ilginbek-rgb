using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static SpeakerBinding.Window ReplayCue(Bird b,int stamp,int id,int shift=0){
            var random=new Random(4763*id+349);var levels=new double[13];
            for(int i=0;i<levels.Length;i++)levels[i]=.1+.8*random.NextDouble();
            var pcm=EdgeEnvelope(levels);
            if(shift!=0){Array.Copy(pcm,0,pcm,shift,pcm.Length-shift);Array.Clear(pcm,0,shift);}
            var s=b.Attention.Speaker;
            b.Time=stamp;b.PersonSeen=false;b.VisiblePerson=null;
            for(int i=0;i<=12;i++)s.ViewAt(stamp-3+.25*i,false,null,0);
            return s.Capture(b,stamp,3,false,pcm);
        }
        static void VoiceReplayChecks(string root){
            MixedCarrierCropChecks(root);
            ReplayBaselineChecks(root);
            RetiredCueChecks();
            CueEvidenceChecks();
            IndependentAfterReplay();
            TrimmedRecallChecks();
            int passed=0,independent=0;
            foreach(int shift in new[]{0,320,943,1280,1600})foreach(double gain in new[]{1,.60}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;var t=p.Speaker;
                var voice=SpeechAxis(0);
                foreach(int at in new[]{45,80,115})t.Learn(voice,at,1);
                t.Recalls=t.Checks=1;t.Error=.8;var stored=t.ProtectedMean;
                var cue=ReplayCue(b,420,1081,shift);var shape=cue.ReplayShape;var act=b.Action;int seed=b.Seed;
                s.Receive(b,cue,voice,true);
                VisibleAfterCue(b,p,BandTest(1),420);
                var verification=VariedUtterance(b,p,425,1081,false,false,gain);
                s.Receive(b,verification,voice,true);s.Receive(b,verification,voice,true);
                if(cue.ReplayShape==null&&shape.Any(x=>x!=0)&&t.Recalls==2&&t.Checks==1&&t.Error==.8&&
                    t.Encounters==3&&p.Engram.Tests==1&&s.Flow[VoiceResult.Repeat]==1)passed++;
                var next=VariedUtterance(b,p,428,93,false,length:10);
                s.Receive(b,next,voice,true);
                if(t.Checks==2&&Near(t.Error,.4)&&t.ProtectedMean==stored&&shape.All(x=>x==0)&&
                    b.Action==act&&b.Seed==seed&&s.Flow.Waiting==0&&Ended(s.Flow)==3)independent++;
            }
            Check(passed==10,"İlk sesin tekrarı yüzü hatırlamayı engellemiyor ve ses güvenini kendi başına artırmıyor");
            Check(independent==10,"Tekrarın ardından ilk süre dolmadan gelen bağımsız kesit sınanıyor ve özet temizleniyor");
            int erased=0;
            foreach(string mode in new[]{"queue","expired","unknown","reset","lock","sleep","timeout","replace","face"}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;var a=SpeechAxis(0);
                foreach(int at in new[]{45,80,115})p.Speaker.Learn(a,at,1);
                var cue=ReplayCue(b,420,1081);var data=cue.ReplayShape;
                if(data==null||data.Length!=598||!data.Any(x=>x!=0))throw new Exception("Geçici ses özeti");
                switch(mode){
                    case "queue":s.Discard(cue,true);break;
                    case "expired":b.Time=424;s.Expire(b);break;
                    case "unknown":s.Receive(b,cue,SpeechAxis(1),true);break;
                    case "reset":s.Clear();break;
                    default:
                        s.Receive(b,cue,a,true);
                        if(mode=="lock")s.Enabled=false;
                        if(mode=="sleep"){b.Action=Act.Uyuyor;s.Expire(b);}
                        if(mode=="timeout"){b.Time=429;s.Expire(b);}
                        if(mode=="replace")s.Receive(b,ReplayCue(b,428,93),a,true);
                        if(mode=="face"){b.Attention.Recall.Enabled=false;s.Expire(b);}
                        break;
                }
                if(cue.ReplayShape==null&&data.All(x=>x==0)&&s.Flow.Waiting==0)erased++;
                s.Clear();
            }
            Check(erased==9,"Kuyruk, izin, uyku, vazgeçme, yeni ipucu ve süre bitiminde geçici ses özeti sıfırlanıyor");
            var clips=Directory.GetFiles(root,"*.wav").OrderBy(x=>x).Select(Pcm).ToArray();
            int caught=0,other=0,different=0;
            foreach(var source in clips){
                var shape=VoiceReplay.Describe(source);
                foreach(int skip in new[]{320,533,957,1280,1600}){
                    if(VoiceReplay.Matches(shape,source.Skip(skip).ToArray()))caught++;
                    if(VoiceReplay.Matches(shape,source.Select(x=>(short)(x*.57)).Skip(skip).ToArray()))caught++;
                }
                foreach(var sample in clips)if(sample!=source){
                    different++;if(VoiceReplay.Matches(shape,sample))other++;
                }
                VoiceReplay.Erase(ref shape);
            }
            Check(clips.Length>=4&&caught==10*clips.Length&&other==0,
                "Açık Türkçe test seslerinde başı kırpılan ve kısılan tekrar "+caught+"/"+10*clips.Length+
                ", ayrı kayıt "+other+"/"+different);
            var pulse=new short[32000];
            for(int j=6000;j<10000;j++)pulse[j]=(short)(j%2==0?2500:-2500);
            var flat=Enumerable.Repeat((short)2900,32000).ToArray();
            Check(VoiceReplay.Describe(null)==null&&VoiceReplay.Describe(new short[32000])==null&&
                VoiceReplay.Describe(new short[2000])==null&&!VoiceReplay.Matches(VoiceReplay.Describe(flat),flat)&&
                !VoiceReplay.Matches(VoiceReplay.Describe(pulse),pulse),
                "Sessizlik, çok kısa kesit, düz ses ve tek darbe tekrar kanıtı sayılmıyor");
            int rejected=0,duplicates=0;
            for(int k=0;k<128;k++){
                var rng=new Random(89341+541*k);var x=new double[13];var y=new double[13];
                for(int j=0;j<x.Length;j++){
                    x[j]=.1+.8*rng.NextDouble();y[j]=(x[j]>.5?.55:.1)+.35*rng.NextDouble();
                }
                var source=EdgeEnvelope(x);var shape=VoiceReplay.Describe(source);
                if(VoiceReplay.Matches(shape,source))duplicates++;
                if(!VoiceReplay.Matches(shape,EdgeEnvelope(y)))rejected++;
                for(int i=0;i<source.Length;i++)source[i]=(short)(((i/3)%2==0?1:-1)*Math.Abs((int)source[i]));
                if(!VoiceReplay.Matches(shape,source))rejected++;
                VoiceReplay.Erase(ref shape);
            }
            Check(duplicates==128&&rejected==256,"128 aynı kesitle 256 benzer ritim veya farklı taşıyıcı birbirinden ayrılıyor");
        }
        static void MixedCarrierCropChecks(string root){
            var clips=Directory.GetFiles(root,"*.wav").OrderBy(p=>p).Select(Pcm).ToArray();
            int matches=0,distinct=0;
            foreach(var clip in clips)foreach(int lead in new[]{0,8000,16000}){
                var longClip=new short[clip.Length+16000];
                for(int i=0;i<longClip.Length;i++)longClip[i]=(short)((i%2==0?1:-1)*3700);
                Array.Copy(clip,0,longClip,lead,clip.Length);
                var full=VoiceReplay.Describe(longClip);var excerpt=VoiceReplay.Describe(clip);
                if(Math.Abs(VoiceReplay.Variation(full)-VoiceReplay.Variation(excerpt))<=8)
                    throw new Exception("Kesit dışındaki taşıyıcı yeterince farklı değil");
                if(VoiceReplay.Matches(full,clip,excerpt)&&VoiceReplay.Matches(excerpt,longClip,full))matches++;
                foreach(var other in clips)if(other!=clip&&!VoiceReplay.Matches(full,other))distinct++;
                VoiceReplay.Erase(ref full);VoiceReplay.Erase(ref excerpt);
            }
            Check(clips.Length==4&&matches==12&&distinct==36,
                "Farklı sesle çevrili dört konuşmanın 12 kesiti iki yönde ayrıştırılıyor, başka konuşmalar 36 kez bağımsız kalıyor");
        }
        static void ReplayBaselineChecks(string root){
            int replay=0,other=0;
            var clips=Directory.GetFiles(root,"*.wav").OrderBy(p=>p).Select(p=>Pcm(p).Select(v=>(short)(v/6)).ToArray()).ToArray();
            foreach(var source in clips){
                var shape=VoiceReplay.Describe(source);
                foreach(int offset in new[]{-26000,-3500,3500,26000}){
                    var shifted=source.Select(v=>(short)(v+offset)).ToArray();
                    var measured=VoiceReplay.Describe(shifted);
                    if(measured==null||!shape.SequenceEqual(measured))throw new Exception("Mikrofon sıfırı tekrar izini değiştirdi");
                    if(VoiceReplay.Matches(shape,shifted)&&VoiceReplay.Matches(shape,shifted.Skip(533).ToArray()))replay++;
                    foreach(var sample in clips)if(sample!=source&&VoiceReplay.Matches(measured,sample))other++;
                    VoiceReplay.Erase(ref measured);
                }
                VoiceReplay.Erase(ref shape);
            }
            Check(clips.Length>=4&&replay==4*clips.Length&&other==0,"Dört mikrofon sıfırında "+replay+" tam ve kırpılmış kayıt çiftinin tekrarı eşleşiyor, farklı konuşmalar ayrı kalıyor");
            const int hop=Acoustics.Rate/100;
            var steps=Enumerable.Range(0,200*hop).Select(i=>(short)((i/hop)%2==0?26000:22000)).ToArray();
            var marked=VoiceReplay.Describe(steps);
            int edge=(int)Math.Round(127.5*Math.Sqrt(2.0/hop));
            Check(marked!=null&&Enumerable.Range(0,marked.Length/2).All(i=>marked[2*i]==0&&marked[2*i+1]==edge)&&
                VoiceReplay.Describe(Enumerable.Repeat(short.MaxValue,steps.Length).ToArray())==null&&
                VoiceReplay.Describe(Enumerable.Repeat(short.MinValue,steps.Length).ToArray())==null,
                "Pencere ortasındaki gerçek basamak ölçülüyor, girişin iki sabit uç değeri belleğe tekrar izi bırakmıyor");
            VoiceReplay.Erase(ref marked);
        }
        static void IndependentAfterReplay(){
            int scored=0,dist=0,near=0;
            for(int k=0;k<128;k++){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;var a=SpeechAxis(0);
                foreach(int when in new[]{45,80,115})p.Speaker.Learn(a,when,1);
                int id=997+19*k;
                var cue=ReplayCue(b,420,id);s.Receive(b,cue,a,true);VisibleAfterCue(b,p,BandTest(1),420);
                var one=VariedUtterance(b,p,425,id,false);s.Receive(b,one,a,true);
                if(s.Flow[VoiceResult.Repeat]!=1)throw new Exception("İlk ses tekrar sayılmadı");
                var r=new Random(4763*id+349);var z=new Random(479831+k*67);var lv=new double[13];
                for(int i=0;i<=12;i++)lv[i]=(r.NextDouble()>.5?.56:.1)+.34*z.NextDouble();
                b.Time=428;
                for(int i=1;i<=12;i++)s.ViewAt(425+i*.25,true,p,lv[i]*.25,.2);
                var next=s.Capture(b,428,3,false,EdgeEnvelope(lv));
                if(next==null||!next.Distinct||!next.Reviewable){s.Discard(next);continue;}
                dist++;int d=0;
                for(int v=one.Rhythm^next.Rhythm;v!=0;v&=v-1)d++;
                if(d<4)near++;
                s.Receive(b,next,a,true);if(p.Speaker.Checks==1)scored++;
            }
            Check(dist>=110&&near>=50&&scored==dist,
                "Tekrardan sonraki ayrı kesit, benzer hece ritminde de sınanıyor · "+scored+"/"+dist);
        }
    }
}
