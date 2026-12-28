using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void FractionalPeerChecks(){
            int cases=0;
            var empty=new PeerTrack[0];
            foreach(double basis in new[]{7.0,100.13,1999.9,65535,3000000.25,1073741823,2147483647.5,2209032000})
            foreach(double phase in new[]{-.5,-.49,-.25,-.1,0,.1,.25,.49,.5})
            foreach(int tail in new[]{4480,4816,16320,4497})
            foreach(int queued in new[]{0,1,640,4171,4480}){
                double origin=basis+phase*SampleTime;
                double delivered=origin+(16000+tail+queued)*SampleTime;
                var clock=new WordClock(delivered,queued,tail*SampleTime,1);
                double start,end;
                if(!clock.TryClip(out start,out end)||Math.Abs(start-origin)>5e-7||Math.Abs(end-(origin+1))>5e-7)
                    throw new Exception("Kesirli ses aralığı "+origin);
                // Lexical exposure times keep their original integer sample convention.
                double word=(Math.Round(delivered*16000)-queued-tail-16000+4800)/16000.0;
                if(clock.EndOf(TimedSymbol('x',.1,.3))!=word)throw new Exception("Sözcük saati kaydı");
                foreach(double dt in new[]{-.000001,0,.000001}){
                    var b=Fresh();var f=b.Attention.Flock;
                    At(b,origin+dt);f.Attend(b,empty);
                    At(b,origin+1.5);f.Attend(b,empty);
                    if((f.Listening(b,clock)!=null)!=(dt<=0))throw new Exception("Kesirli eşlik başlangıcı");
                    f.Clear();At(b,origin+1+dt);f.Attend(b,empty,2);At(b,origin+1.5);
                    if(f.PeerDuring(b,clock)!=(dt<=0))throw new Exception("Kesirli eşlik sonu");
                }
                var bird=Fresh();var flock=bird.Attention.Flock;
                At(bird,origin-.1);flock.Attend(bird,empty);At(bird,origin+2);flock.Attend(bird,empty);
                var seed=bird.Seed;var action=bird.Action;int focus=flock.Focus;
                for(int i=0;i<3;i++){
                    // Same recorded interval with different delivery lag, then
                    // its one-sample neighbour, with distinguishable call shapes.
                    var next=i==0?clock:new WordClock(origin+(16000+4480+i-1)*SampleTime,0,.28,1);
                    flock.Heard(bird,flock.Listening(bird,next),SyntheticCallBand(i));
                }
                var calls=bird.Mind.Peers.Ambient;
                if(calls.Count!=2||!calls.Any(x=>x.Distance(SyntheticCallBand(0))==0)||
                    !calls.Any(x=>x.Distance(SyntheticCallBand(2))==0)||
                    seed!=bird.Seed||action!=bird.Action||focus!=flock.Focus)
                    throw new Exception("Aynı ve komşu ses örnekleri karıştı");
                cases++;
            }
            Check(cases==1440,"1440 kesirli başlangıçta işitme ve görüntü sınırları 1 µs farkı ayırıyor, sözcük saati ve komşu örnek korunuyor");
            FractionalCaptureSweep();
            FractionalBuffers();
        }

        static void FractionalBuffers(){
            int runs=0,queued=0;
            var stream=new short[24000];
            for(int i=0;i<16000;i++)stream[i]=TimingSample(i,1800);
            foreach(double basis in new[]{100.13,65535.0,3000000.25,2147483647.5})
            foreach(double phase in new[]{-.49,-.25,.25,.49})
            foreach(int size in new[]{640,319,79,0})foreach(int batch in new[]{1,3,8}){
                double origin=basis+phase*SampleTime;
                int calls=0;
                using(var ear=new Hearing()){
                    FeedChunks(ear,stream,size,batch,origin,11000,clip=>{
                        if(ear.TailSeconds>.28)queued++;
                        var clock=ear.Timing(clip.Length*SampleTime);
                        double start,end;
                        if(!clock.TryClip(out start,out end)||Math.Abs(start-origin)>5e-7||
                            Math.Abs(end-(origin+1.04))>5e-7||!clock.ByStart(origin)||
                            clock.ByStart(origin+.000001)||!clock.ByEnd(origin+1.04)||
                            clock.ByEnd(origin+1.04+.000001))throw new Exception("Kısmi tampon ve eşlik "+basis+" / "+phase+" / "+size);
                        calls++;
                    });
                }
                if(calls!=1)throw new Exception("Kesirli tampon kaybı");
                runs++;
            }
            Check(runs==192&&queued>0,"192 kesirli akışta kısa ve karışık tamponlar görsel eşliğin başlangıç ve bitişini değiştirmiyor");
        }

        static void FractionalCaptureSweep(){
            int windows=0;
            foreach(double origin in new[]{100.13,2147483647.5,2209032000})
            foreach(int length in new[]{2896,4000,6192,8000,11200,16000,45000,84000})
            for(int i=-50;i<=50;i++)
            foreach(int tail in new[]{4480,4816,16320,4497})foreach(int queued in new[]{0,1,640,4171,4480}){
                double start=origin+i*.01/16000,end=start+length/16000.0;
                double at=start+(length+tail+queued)/16000.0;
                var clock=new WordClock(at,queued,tail/16000.0,length/16000.0);
                foreach(double lag in new[]{0.0,.05}){
                    if(!clock.ByStart(start+lag-lag)||!clock.ByEnd(end+lag-lag)||
                        clock.ByStart(start+.000001+lag-lag)||clock.ByEnd(end+.000001+lag-lag))
                        throw new Exception("İkinci yuvarlama payı "+origin+" / "+length+" / "+i);
                    windows++;
                }
            }
            double from,to;
            bool zero=new WordClock(.1+.2,0,.1,.2).TryClip(out from,out to)&&Near(from,0);
            bool invalid=new WordClock(.3-.000001,0,.1,.2).TryClip(out from,out to);
            Check(windows==96960&&zero&&!invalid,"96960 aralıkta teslim ve görüntü gecikmesi birlikte sınanıyor, oturum öncesi ses geçersiz kalıyor");
        }
    }
}
