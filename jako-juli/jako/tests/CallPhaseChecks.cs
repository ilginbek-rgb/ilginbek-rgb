using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static byte[] PhasePattern(int[] peaks,int variation=0){
            var spectrum=new byte[WordVoice.Width*peaks.Length];
            for(int i=0;i<peaks.Length;i++){
                int start=i*WordVoice.Width+1;
                byte level=(byte)(180+(i*19+variation)%47);
                spectrum[start+peaks[i]]=level;
                if(variation!=0){
                    spectrum[start+(peaks[i]+7)%48]=(byte)(level-1-(i*13+variation)%75);
                    spectrum[start+(peaks[i]+19)%48]=(byte)(level-1-(i*31+variation)%75);
                }
            }
            return spectrum;
        }

        static byte[] PhaseFrames(byte[] source,int width,int repeat,bool reverse){
            int count=source.Length/width;
            var result=new byte[source.Length*repeat];
            for(int i=0;i<count*repeat;i++){
                int at=reverse?count-1-i/repeat:i/repeat;
                Array.Copy(source,at*width,result,i*width,width);
            }
            return result;
        }

        static void CallPhaseChecks(){
            CallFloorChecks();
            CallBalanceChecks();
            CallTransitionChecks();
            var seven=PhasePattern(new[]{8,8,16,16,16,24,24});
            var expected=new byte[PeerCall.Bands*PeerCall.Phases];
            expected[2]=219;expected[4]=36;
            expected[PeerCall.Bands+4]=255;
            expected[2*PeerCall.Bands+4]=36;expected[2*PeerCall.Bands+6]=219;
            var first=PeerCall.FromSpectrum(seven);
            Check(first.SequenceEqual(expected),
                "Yedi pencerenin iki sınırında aynı süre paylaşılıyor · ilk ve son baskın bant "+first[2]+" / "+first[2*PeerCall.Bands+6]);

            int comparisons=0,stretched=0,reversed=0;
            for(int n=7;n<=83;n++)for(int variant=0;variant<4;variant++){
                var bins=Enumerable.Range(0,n).Select(i=>8+(17*i+variant*i*i)%39).ToArray();
                var input=PhasePattern(bins,variant);
                var shape=PeerCall.FromSpectrum(input);
                var backwards=PhaseFrames(shape,PeerCall.Bands,1,true);
                foreach(int repeat in new[]{2,3}){
                    var longer=PhaseFrames(input,WordVoice.Width,repeat,false);
                    var flipped=PhaseFrames(input,WordVoice.Width,repeat,true);
                    if(!shape.SequenceEqual(PeerCall.FromSpectrum(longer)))stretched++;
                    if(!backwards.SequenceEqual(PeerCall.FromSpectrum(flipped)))reversed++;
                    comparisons++;
                }
            }
            Check(comparisons==616&&stretched==0&&reversed==0,
                "Süre ve sıra · "+comparisons+" karşılaştırmada uzatma farkı "+stretched+" · ters okuma farkı "+reversed);

            // Independent reference: explicitly expand each one-band frame
            // to three identical ticks, then count each third separately.
            int exact=0;
            for(int n=7;n<=250;n++){
                int[] peaks=Enumerable.Range(0,n).Select(i=>8+4*((i*7+n)%10)).ToArray();
                var ticks=peaks.SelectMany(k=>Enumerable.Repeat(k/4,3)).ToArray();
                var reference=new byte[PeerCall.Phases*PeerCall.Bands];
                for(int p=0;p<PeerCall.Phases;p++)
                    foreach(var band in ticks.Skip(n*p).Take(n).GroupBy(k=>k))
                        reference[p*PeerCall.Bands+band.Key]=(byte)Math.Round(255.0*band.Count()/n);
                if(reference.SequenceEqual(PeerCall.FromSpectrum(PhasePattern(peaks))))exact++;
            }
            Check(exact==244,"7 ile 250 pencere arasındaki tüm uzunluklar bağımsız süre hesabıyla aynı sonucu veriyor");

            var sharp=PhasePattern(new[]{8,8,8,16,16,16,24,24,24});
            var code=PeerCall.FromSpectrum(sharp);
            var opposite=PeerCall.FromSpectrum(PhaseFrames(sharp,WordVoice.Width,1,true));
            var calls=new List<PeerCall>();
            for(int i=0;i<3;i++)PeerCall.Record(calls,code,60*i);
            Check(code[2]==255&&code[PeerCall.Bands+4]==255&&code[2*PeerCall.Bands+6]==255&&
                PeerCall.Evidence(calls,code)==1&&PeerCall.Evidence(calls,opposite)==0&&calls.Single().Votes==3,
                "Aynı bantlar ters sırada tanıdık çağrı sayılmıyor, karşılaştırma yeni ziyaret eklemiyor");

            var enough=PhasePattern(new[]{0,0,8,0,8,0,8,8});
            var few=PhasePattern(new[]{0,0,8,0,8,8,0,0});
            Check(PeerCall.FromSpectrum(enough)!=null&&PeerCall.FromSpectrum(few)==null,
                "Sınırdaki ses iki bölüme katkı yapsa da tonlu pencere sayısında yalnızca bir kez yer alıyor");
            var sparse=new byte[seven.Length*2];
            for(int i=0;i<7;i++)Array.Copy(seven,i*WordVoice.Width,sparse,2*i*WordVoice.Width,WordVoice.Width);
            var weak=seven.Select(x=>(byte)(x/3)).ToArray();
            var broad=Enumerable.Repeat((byte)180,seven.Length).ToArray();
            Check(PeerCall.FromSpectrum(sparse).SequenceEqual(first)&&PeerCall.FromSpectrum(weak)==null&&
                PeerCall.FromSpectrum(broad)==null&&PeerCall.FromSpectrum(seven.Take(6*WordVoice.Width).ToArray())==null&&
                PeerCall.FromSpectrum(null)==null&&PeerCall.FromSpectrum(new byte[WordVoice.Width+1])==null,
                "Sessiz aralıklar fazları kaydırmıyor, zayıf, kısa, geniş bantlı ve eksik ölçümler eleniyor");
        }
    }
}
