using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static bool SimilarRhythm(int a,int b){
            int count=0;
            for(int d=a^b;d!=0;d&=d-1)if(++count>=4)return false;
            return true;
        }
        static double[] SpanLevels(int quarters,int id){
            return GainLevels(quarters,unchecked(4763*id+349));
        }
        static bool RecentSpan(int x,int first,int y,int second){
            Person p;var bird=TrainingVoice(out p);var s=bird.Attention.Speaker;var axis=SpeechAxis(0);
            var one=VariedUtterance(bird,p,220,first,false,length:x);var detail=one.ReplayShape;
            s.Receive(bird,one,axis,true);
            var two=VariedUtterance(bird,p,250,second,false,length:y);
            if(detail==null||!detail.Any(v=>v!=0)||two==null||!two.Distinct)
                throw new Exception("Ayrıntılı karşılaştırma zamanı");
            s.Receive(bird,two,axis,true);
            bool learned=p.Speaker.Encounters==5;
            if(s.Flow[VoiceResult.Repeat]!=(learned?0:1)||s.Flow.Started!=Ended(s.Flow))
                throw new Exception("Erken çakışma karşılaştırması");
            s.Clear();if(detail.Any(v=>v!=0))throw new Exception("Ayrıntılı iz temizlenmedi");
            return learned;
        }
        // Select collisions before evaluating the new rule, using only the
        // old 24-bit criterion. Each duration can be first or second.
        static int SpanStudy(int seed){
            var random=new Random(seed);
            int[] lengths={8,10,12,16};
            var data=new Dictionary<int,List<KeyValuePair<int,int>>>();
            foreach(int n in lengths){
                var rows=new List<KeyValuePair<int,int>>();
                for(int i=0;i<512;i++){
                    int id=random.Next(1,430000);
                    var pcm=EdgeEnvelope(SpanLevels(n,id));
                    var shape=VoiceReplay.Describe(pcm);
                    if(VoiceReplay.Variation(shape)>=0)
                        rows.Add(new KeyValuePair<int,int>(id,SpeakerBinding.RhythmOf(pcm)));
                    VoiceReplay.Erase(ref shape);
                }
                data.Add(n,rows);
            }
            int total=0,accepted=0,replayed=0;
            foreach(int x in lengths)foreach(int y in lengths)if(x!=y){
                int cases=0;var used=new HashSet<int>();
                foreach(var a in data[x]){
                    foreach(var b in data[y]){
                        if(used.Contains(b.Key)||!SimilarRhythm(a.Value,b.Value))continue;
                        Person p;var bird=TrainingVoice(out p);var s=bird.Attention.Speaker;var axis=SpeechAxis(0);
                        var action=bird.Action;int state=bird.Seed;
                        var first=VariedUtterance(bird,p,220,a.Key,false,length:x);
                        if(first==null||!first.Distinct||first.Rhythm!=a.Value){s.Clear();continue;}
                        var detail=first.ReplayShape;s.Receive(bird,first,axis,true);
                        var second=VariedUtterance(bird,p,281,b.Key,false,length:y);
                        if(second==null||!second.Distinct||second.Rhythm!=b.Value){s.Clear();continue;}
                        if(detail.Any(v=>v!=0)||p.Speaker.Encounters!=4)throw new Exception("Ses geçmişi başlangıcı");
                        s.Receive(bird,second,axis,true);s.Receive(bird,second,axis,true);
                        if(RecentSpan(x,a.Key,y,b.Key)!=(p.Speaker.Encounters==5))
                            throw new Exception("Ayrı iki ses yalnız ayrıntı silinince ayrıştı");
                        if(p.Speaker.Encounters==5&&s.Flow[VoiceResult.Repeat]==0){
                            accepted++;
                            // Clearing one collision must not invalidate an
                            // exact match elsewhere in the same history.
                            s.Receive(bird,VariedUtterance(bird,p,342,a.Key,false,length:x),axis,true);
                            s.Receive(bird,VariedUtterance(bird,p,403,b.Key,false,length:y),axis,true);
                            if(s.Flow[VoiceResult.Repeat]!=2||p.Speaker.Encounters!=5)
                                throw new Exception("Bağımsız kesit, diğer kopyanın denetimini kaldırdı");
                            replayed+=2;
                        }else if(p.Speaker.Encounters!=4||s.Flow[VoiceResult.Repeat]!=1)
                            throw new Exception("Belirsiz süre karşılaştırması başka bir öğrenme yoluna girdi");
                        if(bird.Action!=action||bird.Seed!=state||s.Flow.Waiting!=0||s.Flow.Started!=Ended(s.Flow))
                            throw new Exception("Süre deneyi eyleme veya bekleyen işe dönüştü");
                        s.Clear();used.Add(b.Key);cases++;total++;break;
                    }
                    if(cases==32)break;
                }
            }
            Console.WriteLine("    Süre · başlangıç {0}, eski ölçütle engellenen {1}, ayrılan {2}, tekrarları {3}",
                seed,total,accepted,replayed);
            if(total!=384||replayed!=2*accepted)throw new Exception("Eksik süre dizisi");
            return accepted;
        }
        internal static void SpanReplayChecks(){
            MixedCarrierSpacing();
            int first=SpanStudy(235711),second=SpanStudy(992207);
            Check(first>=64&&second>=68,"İki bağımsız grupta farklı süreli 768 ritim çakışmasında ayrı örnekler geri kazanılıyor");
            // Known coarse matches after cutting 250, 500, 750 or 1000 ms
            // from either end. Include both orders and a lower-volume copy.
            int[,] ids={{5318,8482},{10742,24076},{69276,18313},{151201,134816}};
            int blocked=0;
            for(int cut=1;cut<=4;cut++)for(int front=0;front<2;front++)
            foreach(bool reverse in new[]{false,true})foreach(double gain in new[]{1,.5}){
                var levels=SpanLevels(12,ids[cut-1,front]);var pcm=EdgeEnvelope(levels);
                var part=levels.Skip(front*cut).Take(13-cut).ToArray();
                var trimmed=new short[(12-cut)*Acoustics.Rate/4];
                int offset=front*cut*Acoustics.Rate/4;
                for(int i=0;i<trimmed.Length;i++)trimmed[i]=(short)(gain*pcm[offset+i]);
                Person p;var bird=TrainingVoice(out p);var s=bird.Attention.Speaker;var axis=SpeechAxis(0);
                var one=GainWindow(bird,p,220,reverse?part:levels,reverse?trimmed:pcm,0);
                s.Receive(bird,one,axis,true);
                var two=GainWindow(bird,p,281,reverse?levels:part,reverse?pcm:trimmed,0);
                if(one==null||two==null||!one.Distinct||!two.Distinct||!SimilarRhythm(one.Rhythm,two.Rhythm))
                    throw new Exception("Kırpılmış karşı örnek geçerli değil "+cut+"/"+front+"/"+reverse+"/"+gain);
                s.Receive(bird,two,axis,true);
                if(s.Flow[VoiceResult.Repeat]==1&&p.Speaker.Encounters==4)blocked++;
                s.Clear();
            }
            Check(blocked==32,"Baştan ve sondan kırpılan 32 kopya her iki sırada ve farklı ses düzeylerinde ikinci kez öğrenilmiyor");
            TrimTimingChecks();
        }
        static void MixedCarrierSpacing(){
            int measured=0,blocked=0;
            for(int i=0;i<16;i++)foreach(bool reverse in new[]{false,true}){
                var full=GainLevels(16,190841+i*593);var pcm=EdgeEnvelope(full);
                int start=Acoustics.Rate/2,end=pcm.Length-start;
                for(int j=0;j<pcm.Length;j++)if(j<start||j>=end)
                    pcm[j]=(short)((j/4%2==0?1:-1)*Math.Abs((int)pcm[j]));
                var part=full.Skip(2).Take(13).ToArray();var excerpt=pcm.Skip(start).Take(end-start).ToArray();
                Person person;var bird=TrainingVoice(out person);var sense=bird.Attention.Speaker;var voice=SpeechAxis(0);
                var one=GainWindow(bird,person,220,reverse?part:full,reverse?excerpt:pcm,0);
                if(one==null||!one.Distinct){sense.Clear();continue;}
                int variation=VoiceReplay.Variation(one.ReplayShape);
                sense.Receive(bird,one,voice,true);
                var two=GainWindow(bird,person,250,reverse?full:part,reverse?pcm:excerpt,0);
                if(two!=null&&two.Distinct&&!SimilarRhythm(one.Rhythm,two.Rhythm)&&
                   Math.Abs(variation-VoiceReplay.Variation(VoiceReplay.Describe(reverse?pcm:excerpt)))>8){
                    measured++;sense.Receive(bird,two,voice,true);
                    if(sense.Flow[VoiceResult.Repeat]==1&&person.Speaker.Encounters==4)blocked++;
                }
                sense.Clear();
            }
            Check(measured>=12&&blocked==measured,"Farklı uçları olan aynı ses, bağımsız yüz–ses karşılaşması sayılmıyor · "+blocked+"/"+measured);
        }
        static void TrimTimingChecks(){
            foreach(int gap in new[]{30,60,61}){
                int exact=0,noisy=0,changed=0,independent=0;
                foreach(string mode in new[]{"cut","gain","reverse","noise","other"}){
                    var random=new Random(47041);
                    for(int i=0;i<36;i++){
                        int n=12+random.Next(0,5),cut=random.Next(1,n-7),left=random.Next(0,cut+1);
                        var full=GainLevels(n,random.Next(100,10000000));
                        var pcm=EdgeEnvelope(full);
                        var part=full.Skip(left).Take(n+1-cut).ToArray();
                        var copy=new short[(n-cut)*Acoustics.Rate/4];
                        Array.Copy(pcm,left*Acoustics.Rate/4,copy,0,copy.Length);
                        if(mode=="other"){
                            part=GainLevels(n-cut,random.Next(1,9000000));copy=EdgeEnvelope(part);
                        }
                        if(mode=="gain"||mode=="noise")for(int j=0;j<copy.Length;j++)
                            copy[j]=(short)(mode=="gain"?.48*copy[j]:.75*copy[j]+random.Next(-250,251));
                        bool reverse=mode=="reverse";
                        Person p;var bird=TrainingVoice(out p);var s=bird.Attention.Speaker;var axis=SpeechAxis(0);
                        int seed=bird.Seed;var action=bird.Action;
                        var one=GainWindow(bird,p,220,reverse?part:full,reverse?copy:pcm,0);
                        var data=one.ReplayShape;s.Receive(bird,one,axis,true);
                        var two=GainWindow(bird,p,220+gap,reverse?full:part,reverse?pcm:copy,0);
                        if(two==null||!two.Distinct||data.Any(z=>z!=0)!=(gap<=60))
                            throw new Exception("Kırpma deneyi ayrıntı süresi "+gap);
                        bool coarse=SimilarRhythm(one.Rhythm,two.Rhythm);
                        s.Receive(bird,two,axis,true);s.Receive(bird,two,axis,true);
                        bool stopped=s.Flow[VoiceResult.Repeat]==1;
                        if(seed!=bird.Seed||action!=bird.Action||s.Flow.Waiting!=0||p.Speaker.Encounters!=(stopped?4:5))
                            throw new Exception("Kırpma deneyi başka yola girdi");
                        if(mode=="other"){if(!stopped)independent++;}
                        else{
                            if(coarse&&!stopped)throw new Exception("Kırpılmış kopyanın eski engeli kalktı");
                            if(stopped){if(mode=="noise")noisy++;else exact++;if(!coarse)changed++;}
                        }
                        s.Clear();
                    }
                }
                Console.WriteLine("    Kırpma · {0} sn, engellenen {1}/108, gürültülü {2}/36, ek {3}, bağımsız {4}/36",gap,exact,noisy,changed,independent);
                Check(independent==36&&(gap>60||exact==108&&noisy>=30),
                    "Kırpılmış ses denetimi ayrıntının ömrünü uzatmıyor, bağımsız ses korunuyor · "+gap+" sn");
            }
            LocalChangeChecks();
        }
        static void LocalChangeChecks(){
            int changed=0,carrier=0;
            for(int i=0;i<48;i++){
                var levels=GainLevels(16,193473+379*i);var original=VoiceReplay.Describe(EdgeEnvelope(levels));
                var part=levels.Skip(2).Take(13).ToArray();var pcm=EdgeEnvelope(part);
                int index=Array.IndexOf(part,part.Min());
                part[index]+=.22;
                if(!VoiceReplay.MatchesTrim(original,VoiceReplay.Describe(EdgeEnvelope(part))))changed++;
                for(int j=0;j<pcm.Length;j++)pcm[j]=(short)((j/3%2==0?1:-1)*Math.Abs((int)pcm[j]));
                if(!VoiceReplay.MatchesTrim(original,VoiceReplay.Describe(pcm)))carrier++;
            }
            Check(changed==48&&carrier==48,"Tek bir sessiz bölümün veya taşıyıcının değiştiği 96 benzer kesit birebir kopya sayılmıyor");
        }
    }
}
