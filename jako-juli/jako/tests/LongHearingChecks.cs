using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Generated PCM only. In these fixtures the background excursion
        // never exceeds 55, while each square-wave sample exceeds 700.
        static int CheckLongStream(short[] stream,int bias,int packet,bool finish){
            int cursor=0,calls=0;
            using(var ear=new Hearing()){
                Action<short[]> take=clip=>{
                    int end=(int)Math.Round((ear.BlockEnd-ear.TailSeconds-11100)*Acoustics.Rate);
                    int begin=end-clip.Length;
                    if(begin<cursor||end>stream.Length||clip.Length<9*Acoustics.Hop||
                        clip.Length>=Hearing.PhraseLimit+Hearing.Samples||ear.TailSeconds>1.07)
                        throw new Exception("Uzun kesit sınırı veya yinelenen örnek");
                    var clock=ear.Timing(clip.Length*SampleTime);
                    double first,last;
                    if(!clock.TryClip(out first,out last)||!Near(first,100+begin*SampleTime)||!Near(last,100+end*SampleTime)||
                        !Near(clock.EndOf(TimedSymbol('m',.04,.12)),first+.12))
                        throw new Exception("Uzun sesin sözcük saati kaydı");
                    for(int i=cursor;i<begin;i++)if(Math.Abs(stream[i]-bias)>55)throw new Exception("Kesit arası kayıp");
                    bool signal=false;
                    for(int i=0;i<clip.Length;i++){
                        if(clip[i]!=stream[begin+i])throw new Exception("Kesit içi örnek sırası");
                        if(Math.Abs(clip[i]-bias)>55)signal=true;
                    }
                    if(!signal)throw new Exception("Yalnız arka plandan yeni kesit oluştu");
                    cursor=end;calls++;
                };
                FeedChunks(ear,stream,packet,8,100,11000,take);
                if(finish){ear.Finish(take);ear.Finish(take);}
                for(int i=cursor;i<stream.Length;i++)if(Math.Abs(stream[i]-bias)>55)
                    throw new Exception("Uzun sesin sonu kayboldu · "+i);
            }
            return calls;
        }
        static void LongHearingChecks(){
            int endings=0,pauses=0;
            foreach(int bias in new[]{-12000,0,12000})foreach(int packet in new[]{640,0}){
                foreach(int offset in new[]{0,640,1440,2880})foreach(bool finish in new[]{false,true})
                for(int hop=38;hop<50;hop++){
                    int stop=Hearing.PhraseLimit+offset,trough=5*Acoustics.Rate+Acoustics.Hop*hop;
                    var stream=new short[stop+(finish?0:6400)];
                    for(int i=0;i<stream.Length;i++)stream[i]=(short)(bias+(i>=stop?0:
                        TimingSample(i,i>=trough&&i<trough+Acoustics.Hop?900:2700)));
                    int calls=CheckLongStream(stream,bias,packet,finish);
                    if(calls!=(offset==0&&hop>=41?1:2))throw new Exception("Uzun ses gereksiz bölündü veya sınırı aştı");
                    endings++;
                }
                foreach(int quiet in new[]{1,80,480,640,960,1280,1920,2560,3200,3840,4480})
                foreach(int hop in new[]{-1,39,42,45,48}){
                    int stop=Hearing.PhraseLimit-quiet,trough=5*Acoustics.Rate+Acoustics.Hop*hop;
                    var stream=new short[Hearing.PhraseLimit+6400];
                    for(int i=0;i<stream.Length;i++)stream[i]=(short)(bias+
                        (i>=stop?TimingSample(i,55):TimingSample(i,i>=trough&&i<trough+Acoustics.Hop?900:2700)));
                    CheckLongStream(stream,bias,packet,true);pauses++;
                }
            }
            Check(endings==576&&pauses==330,"906 uzun sesin sonunda sessizlik ve akış bitişi son heceyi silmiyor, zaman ve örnek sırası korunuyor");
            var random=new Random(12073);
            for(int test=0;test<160;test++){
                int bias=random.Next(-10000,10000),length=Hearing.PhraseLimit*3+random.Next(-4200,5120);
                var stream=new short[length];
                for(int i=0;i<length;i++){
                    int phase=i%Hearing.PhraseLimit;
                    int amp=phase>92000?3200-(int)((phase-92000)*.6):3300;
                    stream[i]=(short)(bias+TimingSample(i,amp));
                }
                for(int q=0;q<3;q++){
                    int gap=random.Next(0,5121),end=Math.Min(length,(q+1)*Hearing.PhraseLimit+random.Next(-5120,5121));
                    for(int i=end-gap;i<end;i++)stream[i]=(short)bias;
                }
                CheckLongStream(stream,bias,test%2==0?640:0,true);
            }
            Check(true,"160 çoklu kesimde zayıflayan sesin örnekleri bir kez aktarılıyor, sessiz artık yeni ses sayılmıyor");
            LongSoundContrast();
            PendingSoundCut();
        }
        static void PendingSoundCut(){
            int paths=0;
            foreach(int packet in new[]{640,0})foreach(string mode in new[]{"pump","gap","resume","fallback"}){
                using(var ear=new Hearing()){
                    int late=Hearing.PhraseLimit-Acoustics.Hop,earlier=5*Acoustics.Rate+24*Acoustics.Hop;
                    var stream=TimingTone(2300,Hearing.PhraseLimit);
                    for(int i=0;i<Acoustics.Hop;i++){
                        stream[late+i]=TimingSample(i,900);stream[earlier+i]=TimingSample(i,1300);
                    }
                    ear.BeginDrain(5,1,8);
                    FeedChunks(ear,stream,packet,8,100,11000,clip=>{throw new Exception("Kesim erken yapıldı");});
                    bool reset=mode=="pump"||mode=="gap";
                    if(mode=="pump")ear.Pump(false,null);
                    if(mode=="gap")ear.BeginDrain(6,1,8);
                    int extra=reset?Hearing.PhraseLimit:mode=="resume"?3840:640;
                    int boundary=(reset?5*Acoustics.Rate:mode=="resume"?late:earlier)+Acoustics.Hop/2;
                    int count=0,total=reset?extra:Hearing.PhraseLimit+extra;
                    Action<short[]> take=clip=>{
                        if(clip.Length!=(count++==0?boundary:total-boundary)||reset&&clip.Any(v=>Math.Abs(v)!=2100))
                            throw new Exception("Bekleyen ses kesimi yanlış akışa geçti · "+mode);
                    };
                    FeedChunks(ear,TimingTone(2100,extra),packet,8,106,11000,take);
                    ear.Finish(take);if(count!=2)throw new Exception("Devam sesi kayboldu");
                    paths++;
                }
            }
            Check(paths==8,"Sekiz akışta kesinti bekleyen sınırı siliyor, devam eden seste yeterli son bölüm bırakan en zayıf aralık korunuyor");
        }
        static void LongSoundContrast(){
            int pairs=0;
            foreach(int bias in new[]{-12000,0,12000})foreach(int packet in new[]{640,0})foreach(bool finish in new[]{false,true}){
                byte[] reference=null;
                foreach(int period in new[]{64,80}){
                    var stream=new short[Hearing.PhraseLimit+(finish?0:6400)];
                    int trough=Hearing.PhraseLimit-7*Acoustics.Hop;
                    for(int i=0;i<stream.Length;i++){
                        double sample=i>=Hearing.PhraseLimit?0:i<trough?TimingSample(i,3200):
                            i<trough+Acoustics.Hop?TimingSample(i,720):2200*Math.Sin(2*Math.PI*(i-trough-Acoustics.Hop)/period);
                        stream[i]=(short)(bias+Math.Round(sample));
                    }
                    using(var ear=new Hearing()){
                        byte[] code=null;
                        Action<short[]> take=clip=>{
                            if(code!=null)throw new Exception("Tek ses iki kayıt oldu");
                            code=Acoustics.Encode(clip);
                        };
                        FeedChunks(ear,stream,packet,8,100,11000,take);
                        if(finish)ear.Finish(take);
                        if(!Acoustics.ValidTemplate(code))throw new Exception("Eksik uzun ses izi");
                        if(reference!=null){
                            if(!reference.Take(294*Acoustics.Stride).SequenceEqual(code.Take(294*Acoustics.Stride))||
                                !(Acoustics.Distance(reference,code)>0))throw new Exception("Ayrım son 120 ms içinde korunmadı");
                            pairs++;
                        }
                        reference=code;
                    }
                }
            }
            Check(pairs==12,"İlk 5,88 saniyesi aynı 12 yapay ses çiftinde son 120 ms akustik izde ayırt edilebiliyor");
        }
    }
}
