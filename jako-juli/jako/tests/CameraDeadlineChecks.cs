using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static readonly double[] CameraOrigins={9,26,57,121,1017,65529,1073741817,2147483641};
        static readonly double[] CameraDelays={.01,.03,.08,.1,.2,.3,.45,.6,.9,1.1,1.8,2.3,2.499};
        // Age clocks near changes in floating point spacing. Test one
        // 100 ns tick on smaller clocks and a microsecond at large ages.
        static void CameraExampleEdgeChecks(){
            int eligible=0,lost=0,extra=0,disagree=0;
            var cup=new[]{Cutout(41,0,0)};
            foreach(double origin in CameraOrigins)for(int p=0;p<20;p+=2)
            foreach(double delay in CameraDelays)foreach(int side in new[]{-1,0,1}){
                var b=Fresh();var s=b.Attention.Language;
                double start=origin+.05*p;
                foreach(int n in new[]{0,2,4,6}){
                    At(b,start+n+(n==6?1:delay));CameraView(b,cup,n==6?1:delay);
                }
                At(b,start+8+side*(origin<65530?1e-7:1e-6));
                var item=s.Begin(b,"x");
                bool example=item.Example!=null,field=item.Field!=null&&item.Field.Consume();
                if(side<=0){eligible++;if(!example)lost++;}
                else if(example)extra++;
                if(example!=field||item.Field==null||item.Field.Consume()||b.Mind.Vision.Encounters[41]!=1)disagree++;
            }
            Console.WriteLine("    Görsel örnek · {0} uygun, kayıp {1}, fazla {2}, ayrışma {3}",eligible,lost,extra,disagree);
            Check(eligible==2080&&lost+extra+disagree==0,"Sekiz saniyelik tek görsel örneğin sonu, nesne desteğiyle aynı saati izliyor");
        }
        static void CameraLagTickChecks(){
            int n=0,errors=0;
            // Actual DateTime ticks, independent of the rounded millisecond
            // clock used by CameraView. Only the delivery limit is exclusive.
            foreach(double start in new[]{9.1,26.2,1017.8,65529.35})
            foreach(bool slow in new[]{false,true})for(int end=-1;end<=1;end++)for(int lag=-1;lag<=1;lag++){
                var b=Fresh();var s=b.Attention.Language;
                var empty=new RoomItem[0];var cup=new[]{new RoomItem{Class=41,X=.15}};
                At(b,start);CameraView(b,empty);var episode=s.Begin(b,"t",false,true);
                var tokens=new List<HeardWord>{Symbol('x')};
                if(!slow)s.Recognized(b,episode,tokens);
                At(b,start+2);CameraView(b,empty);
                At(b,start+4);CameraView(b,cup);
                At(b,start+7);s.Tick(b);
                var sample=CameraEpoch.AddSeconds(start+6).AddTicks(end);
                var received=sample.AddTicks(25000000+lag);
                At(b,start+8.5+(end+lag)*1e-7);
                s.See(b,cup,sample,received,null);s.See(b,cup,sample,received,null);
                At(b,start+10);if(slow)s.Recognized(b,episode,tokens);s.Tick(b);s.Tick(b);
                var m=b.Mind.Language;var word=m.Entries.Single();
                bool expected=end<=0&&lag<0;
                if(word.Receptive.Trials[2]!=1||m.ReceptivePool.Present[TrendCue]!=(expected?1:0)||
                    (word.Support[TrendCue]>0)!=expected||word.Voice.Heard!=1||!m.Valid(b.ObservationTime))errors++;
                n++;
            }
            Check(n==72&&errors==0,"Kamera ve teslim sınırının iki yanında birer saat adımı ayrılıyor, yinelenen kare kanıt eklemiyor");
        }
        static void CameraOutcomeEdgeChecks(){
            var cup=new[]{new RoomItem{Class=41,X=.15}};
            int n=0,lost=0,extra=0,wrong=0;
            foreach(double origin in CameraOrigins)for(int p=0;p<20;p++)
            foreach(int side in new[]{-1,0,1})foreach(bool blind in new[]{false,true}){
                var b=Fresh();var s=b.Attention.Language;double start=origin+.05*p;
                foreach(int t in new[]{-1,0,2,4,6}){
                    if(blind&&t==6)continue;
                    At(b,start+t);CameraView(b,cup);
                }
                At(b,start+8+side*(origin<65530?1e-7:1e-6));
                if(!blind)CameraView(b,cup);
                s.Mark(b,Surrounding.Water);s.Mark(b,Surrounding.Water);
                var m=b.Mind.Vision;bool hit=m.Consequences[41*3+1]>0;
                if(!blind&&side<=0&&!hit)lost++;
                if((blind||side>0)&&hit)extra++;
                if(m.Trials[41]!=(blind?0:1)||m.Encounters[41]!=1||!m.Valid(b.ObservationTime))wrong++;
                n++;
            }
            Console.WriteLine("    Görsel sonuç · {0} dizi, eksik {1}, fazla {2}, yanlış {3}",n,lost,extra,wrong);
            Check(n==960&&lost+extra+wrong==0,"Sekiz saniye dahil, kesilen görüş ve yinelenen sonuç ek kanıt üretmiyor");
        }
        static void CameraDeadlineChecks(){
            CameraEdgeChecks();
            CameraExampleEdgeChecks();
            CameraLagTickChecks();
            CameraOutcomeEdgeChecks();
            int n=0,lost=0,extra=0,disagree=0,invalid=0;
            foreach(double origin in CameraOrigins)for(int p=0;p<20;p++)
            foreach(double delay in CameraDelays)foreach(int side in new[]{-1,0,1}){
                double start=origin+.05*p,capture=6+side*.000001;
                var word=BoundaryWord(start,capture,delay,false,false,false);
                bool hit=word.Scenes[TrendCue]>0,link=word.Receptive.Links.Any(x=>x.Cue==TrendCue);
                if(hit!=link)disagree++;
                if(!hit&&side<=0)lost++;
                if(hit&&side>0)extra++;
                if(word.Receptive.Trials[2]!=1||!Near(word.Support[TrendCue],side>0?0:1-.40*capture/6))invalid++;
                n++;
            }
            Console.WriteLine("    Son kare · {0} dizi, eksik {1}, fazla {2}, ayrışma {3}, destek veya deneme {4}",n,lost,extra,disagree,invalid);
            Check(n==6240&&lost+extra+disagree+invalid==0,"Sınırda teslim edilen nesne için alıcı isabeti ve bağlam desteği uyuşuyor");
        }
        static void CameraEdgeChecks(){
            foreach(string mode in new[]{"open","bridge","tail","pair"}){
                int n=0,lost=0,extra=0,wrong=0;
                foreach(double origin in CameraOrigins)for(int p=0;p<20;p+=3)
                foreach(double delay in CameraDelays)foreach(int side in new[]{-1,0,1}){
                    double start=origin+.05*p,offset=side*(origin<65530?1e-7:1e-6);
                    var b=Fresh();var s=b.Attention.Language;
                    var cup=new[]{new RoomItem{Class=41,X=.15}};var empty=new RoomItem[0];
                    Action<double,bool> frame=(when,seen)=>{
                        At(b,start+when+delay);
                        CameraView(b,seen?cup:empty,delay);CameraView(b,seen?cup:empty,delay);
                    };
                    At(b,start);if(mode!="open")CameraView(b,mode=="pair"?cup:empty);
                    var episode=s.Begin(b,"t",false,true);
                    var tokens=new List<HeardWord>{Symbol('x')};
                    bool slow=p%2==0;
                    if(!slow)s.Recognized(b,episode,tokens);
                    if(mode=="open"){frame(offset,true);frame(2,true);frame(4,false);}
                    if(mode=="bridge"){frame(3+offset,true);frame(5,true);}
                    if(mode=="tail"){frame(1,false);frame(3+offset,false);}
                    if(mode=="pair"){frame(3+offset,true);frame(5,false);}
                    At(b,start+10);if(slow)s.Recognized(b,episode,tokens);s.Tick(b);s.Tick(b);
                    var m=b.Mind.Language;var word=m.Entries.Single();
                    bool eligible=mode=="tail"?side>=0:side<=0;
                    long trials=word.Receptive.Trials[2],hits=m.ReceptivePool.Present[TrendCue];
                    if(eligible&&trials==0)lost++;
                    if(!eligible&&trials!=0)extra++;
                    if(hits!=(eligible&&mode!="tail"?1:0)||trials>1||word.Voice.Heard!=1||!m.Valid(b.ObservationTime)||
                        (mode=="pair"&&b.Mind.Vision.Encounters[41]!=(eligible?1:0)))wrong++;
                    n++;
                }
                Console.WriteLine("    Kamera · {0}, {1} dizi, eksik {2}, fazla {3}, yanlış {4}",mode,n,lost,extra,wrong);
                Check(n==2184&&lost+extra+wrong==0,"Bağımsız kareler ve kesintiler zamanın büyüklüğünden etkilenmiyor · "+mode);
            }
        }
    }
}
