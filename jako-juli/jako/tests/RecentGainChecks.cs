using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void RecentGainChecks(){
            int passed=0,protectedCount=0,extra=0,separate=0;
            foreach(bool regular in new[]{false,true}){
                var r=new Random(4329277+12);
                for(int i=0;i<96;i++){
                    var one=GainLevels(12,1795043+36809*i);var two=one;
                    int ms=r.Next(1,120);
                    double gain=.4+.6*r.NextDouble(),depth=.27+.55*r.NextDouble();
                    double frequency=.28+1.66*r.NextDouble(),phase=2*Math.PI*r.NextDouble();
                    if(regular){
                        var pattern=new Random(6368873+13981*i);two=new double[13];
                        foreach(var values in new[]{two,one})for(int j=0;j<=12;j++)
                            values[j]=(j%2==0?.58:.1)+.31*pattern.NextDouble();
                    }
                    Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;
                    var axis=SpeechAxis(0);var action=b.Action;int seed=b.Seed;
                    var first=GainWindow(b,p,220,one,EdgeEnvelope(one),0);
                    if(first==null||!first.Distinct){s.Discard(first);s.Clear();continue;}
                    var detail=first.ReplayShape;
                    s.Receive(b,first,axis,true);var mean=p.Speaker.ProtectedMean;
                    var input=GainCopy(two,ms,gain,regular?0:depth,frequency,phase);
                    var second=GainWindow(b,p,i%2==0?255:270,two,input,ms);
                    if(second==null||!second.Distinct){s.Discard(second);s.Clear();continue;}
                    s.Receive(b,second,axis,true);s.Receive(b,second,axis,true);
                    if(regular){if(p.Speaker.Encounters==5)separate++;}
                    else{
                        passed++;
                        if(s.Flow[VoiceResult.Repeat]==1&&p.Speaker.Encounters==4&&p.Speaker.ProtectedMean==mean){
                            protectedCount++;
                            int d=0;for(int mask=first.Rhythm^second.Rhythm;mask!=0;mask&=mask-1)d++;
                            if(d>3)extra++;
                        }
                    }
                    if(b.Action!=action||b.Seed!=seed||s.Flow.Started!=2||Ended(s.Flow)!=2||s.Flow.Waiting!=0)
                        throw new Exception("Yakın ses kıyaslaması başka sonuç üretti");
                    At(b,281);s.Expire(b);
                    if(detail.Any(x=>x!=0))throw new Exception("Tekrar eski izi uzattı");
                    s.Clear();
                }
            }
            Check(passed==52&&3*protectedCount>=2*passed&&2*extra>=passed,
                "Değişken kazançlı yakın kopyalar · engel "+protectedCount+"/"+passed+", kaba ritim dışında "+extra);
            Check(separate==88,"Tekrarlanan aynı vuruş düzeninde 88 bağımsız kesit ayrı kalıyor");
            HarmonicGainChecks();
        }
        static short[] HarmonicSignal(int hz){
            var carrier=new short[Acoustics.Rate];
            for(int i=0;i<carrier.Length;i++){
                double phase=2*Math.PI*i*hz/Acoustics.Rate;
                carrier[i]=(short)(16000*(Math.Sin(phase)+.27*Math.Sin(2*phase+.9)+.12*Math.Sin(3*phase)));
            }
            return carrier;
        }
        static short[] IrregularLevels(short[] carrier,int seed){
            var r=new Random(seed);var output=new short[3*Acoustics.Rate];int end=0;double previous=0;
            while(end<output.Length){
                int start=end;end=Math.Min(output.Length,start+r.Next(1080,4230));
                double gain=Math.Exp(-3.2*r.NextDouble())*.6;int ramp=r.Next(24,185);
                for(int i=start;i<end;i++){
                    double u=Math.Min(1,(i-start)/(double)ramp);
                    output[i]=(short)(carrier[i%carrier.Length]*(previous+(gain-previous)*u));
                }
                previous=gain;
            }
            return output;
        }
        static void HarmonicGainChecks(){
            var original=HarmonicSignal(233);var changed=HarmonicSignal(238);
            var r=new Random(9137719);int copies=0,other=0;
            for(int i=0;i<48;i++){
                int key=4419839+39659*i,ms=r.Next(1,120);
                double depth=.32+.41*r.NextDouble(),frequency=.44+1.02*r.NextDouble(),phase=2*Math.PI*r.NextDouble();
                var first=IrregularLevels(original,key);var shape=VoiceReplay.Describe(first);
                var second=IrregularLevels(changed,key);
                if(VoiceReplay.Matches(shape,GainCopy(first,ms,.75,depth,frequency,phase)))copies++;
                if(VoiceReplay.Matches(shape,GainCopy(second,ms,.75,depth,frequency,phase)))other++;
            }
            Check(copies>=28&&other==0,"Aynı düzensiz ses düzeyinde yakın frekanslar ayrılıyor · "+copies+"/48 kopya, "+other+" yanlış eşleşme");
        }
    }
}
