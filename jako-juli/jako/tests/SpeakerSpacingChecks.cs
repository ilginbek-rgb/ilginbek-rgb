using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // The two birds hear the same eligible phrases. The dense stream
        // additionally contains unrelated phrases during each waiting period.
        static void SpeakerSpacingChecks(){
            int histories=0,learned=0,ready=0;
            foreach(int gap in new[]{4,5,6,7,10,25})for(int seed=1;seed<=12;seed++){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                var control=Fresh();var q=SpeakerOwner(control);var sparse=control.Attention.Speaker;
                p.Speaker.Learn(SpeechAxis(0),100,1);q.Speaker.Learn(SpeechAxis(0),100,1);
                double last=100;int expected=0;
                for(int t=gap;t<=150;t+=gap){
                    int id=seed*1000+t,at=100+t;
                    var voice=SpeechAxis(0,.08*Math.Sin(id));
                    var clip=VariedUtterance(b,p,at,id);
                    s.Receive(b,clip,voice,true);s.Receive(b,clip,voice,true);
                    if(at-last>=25){
                        sparse.Receive(control,VariedUtterance(control,q,at,id),voice,true);
                        expected++;last=at;
                    }
                    if(p.Speaker.Encounters!=q.Speaker.Encounters||p.Speaker.Last!=q.Speaker.Last||
                        p.Speaker.Coherence!=q.Speaker.Coherence||!p.Speaker.Mean.SequenceEqual(q.Speaker.Mean))
                        throw new Exception("Yakın kesitler bağımsız örneği değiştirdi "+gap+" / "+seed+" / "+at);
                }
                if(s.Flow.Waiting!=0||Ended(s.Flow)!=s.Flow.Started||p.Speaker.Encounters!=1+expected||
                    b.Seed!=77||b.Action!=Act.Bakiniyor||b.VocalMotif!=0)
                    throw new Exception("Konuşma sıklığı zaman sınırını veya seçimi değiştirdi");
                if(gap<7){
                    histories++;learned+=p.Speaker.Encounters-1;
                    if(p.Speaker.Evidence(SpeechAxis(0),260,1)>0)ready++;
                }
            }
            Console.WriteLine("    Sık konuşma · {0} geçmiş · {1} bağımsız güncelleme · {2} ses kanıtı",histories,learned,ready);
            Check(histories==36&&learned==192&&ready==36,
                "Sık konuşmada yeni ifade bekleme saatini sıfırlamıyor, altı farklı hızda seyrek denetimle aynı ağırlıklar kalıyor");
            SpacingReplayChecks();
            SpacingBoundaryChecks();
            ShortSpacingChecks();
            SpacingMarkChecks();
        }

        static short[] SpacingEnvelope(int id,int length,bool similar){
            var random=new Random(4763*id+349);var other=new Random(847763+743*id);
            var levels=new double[length+1];
            for(int i=0;i<levels.Length;i++){
                double value=.1+.8*random.NextDouble();
                levels[i]=similar?(value>.5?.56:.1)+other.NextDouble()*.34:value;
            }
            var pcm=new short[Acoustics.Rate*length/4];
            for(int i=0;i<pcm.Length;i++){
                int k=Math.Max(0,Math.Min(length,(int)Math.Round(4*(i/(double)Acoustics.Rate-.055))));
                pcm[i]=(short)((i%2==0?1:-1)*Math.Exp(5+4*levels[k]));
            }
            return pcm;
        }

        static void SpacingMarkChecks(){
            // Separate seeds from the end-to-end trials above. Test imperfect
            // copies and genuinely different sounds with a similar cadence.
            int copies=0,shifted=0,near=0,other=0,total=0;
            int[] offsets={320,943,1280,1600};
            foreach(int length in new[]{7,8,12})for(int j=0;j<256;j++){
                int id=54139+83*j;
                var pcm=SpacingEnvelope(id,length,false);
                int rhythm=SpeakerBinding.RhythmOf(pcm);
                var shape=VoiceReplay.Describe(pcm);
                var mark=new VoiceReplay.CueMark(shape,true);
                VoiceReplay.Erase(ref shape);
                for(int k=0;k<4;k++){
                    var test=k==0||k==3?pcm.Select(x=>(short)(x*.65)).ToArray():
                        SpacingEnvelope(k==1?id:id+1,length,k==1);
                    if(k==3){
                        int offset=offsets[j%4];
                        Array.Copy(test,0,test,offset,test.Length-offset);Array.Clear(test,0,offset);
                    }
                    if(!mark.Matches(VoiceReplay.Describe(test),rhythm!=0&&rhythm==SpeakerBinding.RhythmOf(test)))continue;
                    if(k==0)copies++;else if(k==1)near++;else if(k==2)other++;else shifted++;
                }
                total++;
            }
            Console.WriteLine("    Aralık işareti · {0} dizi · kısık {1} · kaymış {2} · benzer {3} · farklı {4}",
                total,copies,shifted,near,other);
            Check(total==768&&copies>=760&&shifted>=700&&near<=3&&other==0,
                "Ayrı ses dizilerinde zayıflatılan ve kaydırılan kopyalar ile benzer ritimli yeni sesler ayrılıyor");
        }

        static void SpacingReplayChecks(){
            int count=0;
            for(int seed=1;seed<=12;seed++)foreach(int mode in new[]{1,2,3}){
                Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;
                var original=p.Speaker.ProtectedMean;
                for(int i=1;i<=30;i++){
                    int id=seed*1000+(mode==1?1:mode==2?i%2+1:5*i);
                    var w=VariedUtterance(b,p,115+5*i,id);
                    s.Receive(b,w,SpeechAxis(mode==3?2:0),true);
                    if(p.Speaker.Encounters!=3||p.Speaker.ProtectedMean!=original||s.Flow.Waiting!=0)
                        throw new Exception("Tekrar veya ikinci ses sahte destek üretti "+mode);
                    count++;
                }
                s.Receive(b,VariedUtterance(b,p,270,seed*1000+873),SpeechAxis(0),true);
                if(p.Speaker.Encounters!=4||p.Speaker.Last!=270||s.Flow.Started!=Ended(s.Flow))
                    throw new Exception("Bir tekrar dizisi sonraki farklı ifadeyi bastırdı");
            }
            Check(count==1080,"1.080 tek veya dönüşümlü tekrar ve uyumsuz ses ek kanıt üretmiyor, sonraki bağımsız kesit korunuyor");
        }

        static void SpacingBoundaryChecks(){
            int n=0;
            foreach(string mode in new[]{"late","past","clear","permission","face","lock","rollback","removed","sleep"}){
                Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;
                var first=VariedUtterance(b,p,120,1081);var shape=first.ReplayShape;
                s.Receive(b,first,SpeechAxis(0),true);
                if(shape==null||shape.Any(x=>x!=0)||s.Flow[VoiceResult.Spacing]!=1)
                    throw new Exception("Aralığı dolmamış ifadenin ayrıntılı özeti kaldı");
                switch(mode){
                    case "clear":s.Clear();break;
                    case "permission":s.Enabled=false;s.Enabled=true;break;
                    case "face":b.Attention.Recall.Enabled=false;b.Attention.Recall.Enabled=true;break;
                    case "lock":p.Speaker.Lock();s.Expire(b);p.Speaker.Unlock();break;
                    case "rollback":At(b,119);s.Expire(b);break;
                    case "removed":b.People.Remove(p);s.Expire(b);b.People.Add(p);break;
                    case "sleep":b.Action=Act.Uyuyor;s.Expire(b);b.Action=Act.Bakiniyor;break;
                }
                var second=VariedUtterance(b,p,mode=="past"?146:145,1081);
                if(mode=="late")At(b,147.5);
                s.Receive(b,second,SpeechAxis(0),true);
                if(p.Speaker.Encounters!=(mode=="late"?3:4)||s.Flow.Waiting!=0)
                    throw new Exception("Geçici tekrar işaretinin ömrü "+mode);
                n++;
            }
            Check(n==9,"25 saniye sınırı alınma anına göre korunuyor, oturum veya izin kesilirse geçici işaret siliniyor");
        }

        static void ShortSpacingChecks(){
            int missed=0,blocked=0,copies=0,different=0;
            foreach(int len in new[]{7,8,9,12,16})foreach(bool same in new[]{true,false})
            for(int j=0;j<48;j++){
                Person p;var b=TrainingVoice(out p);var s=b.Attention.Speaker;int id=145121+17*j;
                var first=VariedUtterance(b,p,120,id,true,false,1,len);
                if(first==null||!first.Distinct)continue;
                s.Receive(b,first,SpeechAxis(0),true);
                var next=VariedUtterance(b,p,140,same?id:id+1,true,false,.65,len);
                if(next==null||!next.Distinct)continue;
                s.Receive(b,next,SpeechAxis(0),true);
                if(same){copies++;if(p.Speaker.Encounters==4)missed++;}
                else{different++;if(p.Speaker.Encounters!=4)blocked++;}
            }
            Console.WriteLine("    Kısık tekrar · kaçan {0}/{1} · hatalı engel {2}/{3}",missed,copies,blocked,different);
            Check(copies>=235&&different>=235&&missed==0&&blocked==0,
                "1,75–4 saniyelik ifadelerde ses düzeyi değişse de tekrarlar ile yeni içerik ayrı sınanıyor");
        }
    }
}
