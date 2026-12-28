using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static short[] SoundEnding(int frames,int remainder,int period){
            int hop=Acoustics.Hop;
            var clip=new short[frames*hop+remainder];
            for(int i=0;i<6*hop;i++)clip[i]=(short)(6000*Math.Sin(2*Math.PI*i/47));
            if(period>0)for(int i=0;i<remainder;i++)
                clip[frames*hop+i]=(short)(8500*Math.Sin(2*Math.PI*i/period+.6));
            return clip;
        }

        static void AcousticEndingChecks(string dir){
            int hop=Acoustics.Hop,width=Acoustics.Stride,pitched=0;
            for(int n=1;n<hop;n++){
                var quiet=SoundEnding(12,n,0);var changed=SoundEnding(12,n,41);
                var blank=Acoustics.Encode(quiet);var heard=Acoustics.Encode(changed);
                int last=heard.Length-width;
                if(heard.Length!=width*(12+(n>=hop/2?1:0))||blank[last+1]!=0||heard[last+1]==0||
                    !heard.Take(last).SequenceEqual(blank.Take(last))||Acoustics.Distance(blank,heard)<=0||
                    !Acoustics.Encode(changed.Select(x=>(short)(x-22000)).ToArray()).SequenceEqual(heard))
                    throw new Exception("Kısmi son pencerenin ses, süre veya sıfır düzeyi bozuldu · "+n);
                if(heard[last]!=0){
                    if(heard[last]!=41||n<=hop-Acoustics.MaxPeriod+41)
                        throw new Exception("Eksik dönem duyulmuş gibi kaydedildi · "+n);
                    pitched++;
                }
                // Word pitch and envelope have their own established grids.
                var word=Acoustics.EncodeWord(changed);var old=Acoustics.EncodeWord(quiet);
                if(word.Length!=12*width||!word.SequenceEqual(old))
                    throw new Exception("Sözcük özelliğinin zaman ızgarası değişti");
            }
            Check(pitched>110,"319 farklı uzunlukta son ses enerji bırakıyor · "+pitched+" doğrulanmış dönem, hatalı perde yok");
            foreach(int n in new[]{1,79,159,160,161,319}){
                var silent=new short[9*hop+n];
                var shifted=Enumerable.Repeat((short)24000,silent.Length).ToArray();
                if(Acoustics.Encode(silent)!=null||Acoustics.Encode(shifted)!=null)
                    throw new Exception("Sabit mikrofon düzeyi işitsel iz oluşturdu");
                var click=SoundEnding(12,n,0);click[click.Length-1]=16000;
                var pulse=Acoustics.Encode(click);
                if(pulse[pulse.Length-width]!=0)throw new Exception("Tek örnekten perde üretildi");
            }
            var strong=SoundEnding(12,240,41);Array.Clear(strong,0,12*hop);
            var weak=strong.Select(x=>(short)(x/10)).ToArray();
            Check(Acoustics.Encode(strong)!=null&&Acoustics.Encode(weak)==null&&
                Acoustics.Encode(strong.Skip(strong.Length-9*hop+1).ToArray())==null,
                "İşitilebilir son ses enerji hesabına katılıyor, zayıf uç, sessizlik ve tek darbe perdeye dönüşmüyor");
            var full=SoundEnding(Acoustics.MaxFrames,Hearing.MaximumClip%hop,53);
            for(int i=6*hop;i<40*hop;i++)full[i]=(short)(6000*Math.Sin(2*Math.PI*i/47));
            var code=Acoustics.Encode(full);
            Check(full.Length==Hearing.MaximumClip&&code.Length==Acoustics.MaxFrames*width&&
                code[code.Length-width+1]>0&&Acoustics.ValidTemplate(code),
                "En uzun izinli kesitte son örnekler eski şablon sınırı içinde kalıyor");
            int clips=0;
            foreach(int n in new[]{1,79,159,160,161,240,319})foreach(int packet in new[]{0,79,320,640}){
                var stream=SoundEnding(12,n,41);var reference=Acoustics.Encode(stream);
                int seen=0;
                using(var ear=new Hearing()){
                    Action<short[]> take=clip=>{
                        double start,end;
                        if(!ear.Timing(clip.Length/(double)Acoustics.Rate).TryClip(out start,out end)||
                            !Near(start,100)||!Near(end,100+stream.Length/(double)Acoustics.Rate)||
                            !Acoustics.Encode(clip).SequenceEqual(reference))
                            throw new Exception("Aktarımın son parçası veya özgün ses saati değişti");
                        seen++;
                    };
                    FeedChunks(ear,stream,packet,8,100,11000,take);
                    ear.Finish(take);ear.Finish(take);
                }
                if(seen!=1)throw new Exception("Kısmi aralık ayrı bir karşılaşmaya dönüştü");
                clips++;
            }
            Check(clips==28,"28 paket düzeninde son bölüm tek kesitte ve kendi örnek saatinde kaldı");
            var bird=Fresh();var scene=bird.Attention.Language;At(bird,100);
            var clock=new WordClock(100,0,0,full.Length/(double)Acoustics.Rate);
            var item=scene.Begin(bird,"kesit",clock:clock);
            var sound=scene.Nonverbal(bird,item,code);
            var replay=scene.Nonverbal(bird,scene.Begin(bird,"kopya",clock:clock),code);
            var store=new Store(dir);store.Save(bird);var saved=Store.Read(store.FileName).Sounds.Single();
            Check(sound!=null&&replay==null&&saved.Heard==1&&saved.Template.SequenceEqual(code),
                "Son aralığın özellikleri tek duyumla kayda giriyor ve yeniden okunuyor");
        }
    }
}
