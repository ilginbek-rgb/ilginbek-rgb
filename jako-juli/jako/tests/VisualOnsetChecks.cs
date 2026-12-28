using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Previous right-endpoint filter. Also run it at 20 kHz as an
        // independent numerical approximation to its continuous limit.
        static double[] PreviousVisualResponse(int hz,double first,double decay,double expectation=0){
            double dt=1.0/hz,previous=0,adaptation=0,level=0;
            var result=new double[41];
            for(int i=0;i<=4*hz;i++){
                double t=i/(double)hz;
                double input=Math.Max(first*Math.Exp(-t/decay),expectation*Math.Exp(-t/12));
                double delta=Math.Max(0,input-previous);previous=input;
                adaptation+=(input-adaptation)*(1-Math.Exp(-dt/2.1));
                double drive=Life.Unit(input*(1-.76*adaptation)+.6*delta);
                level+=(drive-level)*(1-Math.Exp(-dt*(drive>level?10:1.25)));
                if(i%(hz/10)==0)result[i/(hz/10)]=level;
            }
            return result;
        }
        static Bird TimedVisualOnset(string mode,double origin){
            var b=Fresh();var r=b.Attention.Recall;r.Enabled=true;
            var p=new Person();b.People.Add(p);
            for(int j=-5;j<=0;j++){
                double t=origin+j*.1;At(b,t);
                b.PersonSeen=mode=="motion"||mode=="face"&&j==0;
                b.FaceArea=b.PersonSeen?.08:0;b.FaceX=mode=="motion"&&j==0?.24:0;
                if(mode=="recall"&&j==0)r.RecordError(p,.62,t,1);
                b.Attention.BodySense.Sample(b,t,true,true,
                    new FaceObservation(j==0?300:299.5,b.PersonSeen?1:0,b.PersonSeen?1:0));
            }
            return b;
        }
        static double[] TimedVisualResponse(int hz,string mode,double origin,bool extraReads){
            var b=TimedVisualOnset(mode,origin);var body=b.Attention.BodySense;
            var result=new double[41];result[0]=body.Activation(origin);
            for(int i=1;i<=4*hz;i++){
                double now=origin+i/(double)hz;At(b,now);
                var view=new FaceObservation(300+Math.Floor(i*2.0/hz)*.5,b.PersonSeen?1:0,b.PersonSeen?1:0);
                if(extraReads){
                    body.Activation(now+.1);body.Activation(now-.5/hz);
                    body.Activation(now+.5);body.Activation(double.NaN);
                }
                body.Sample(b,now,true,true,view);
                if(extraReads)body.Sample(b,now,true,true,view);
                if(i%(hz/10)==0)result[i/(hz/10)]=body.Activation(now);
            }
            if(b.Action!=Act.Bakiniyor||b.Seed!=77||b.VocalMotif!=0||
                b.People[0].Engram.Tests!=(mode=="recall"?1:0)||
                b.Mind.Senses.Contact.Episodes.Sum()!=(mode=="recall"?0:1))
                throw new Exception("Görsel okuma yeni deneyim veya seçim üretti");
            return result;
        }
        static void VisualOnsetChecks(){
            int n=0;
            foreach(string mode in new[]{"face","motion","recall"}){
                double initial=mode=="face"?1:mode=="motion"?.36:.62;
                double decay=mode=="recall"?2.2:.6;
                var limit=PreviousVisualResponse(20000,initial,decay);
                var fine=TimedVisualResponse(1000,mode,100,false);
                double old=0,updated=0,range=0;
                foreach(double origin in new[]{100.0,86400.03,2209032000.0})
                foreach(int hz in new[]{10,20,30,40,60,80,100,120,240}){
                    var baseline=PreviousVisualResponse(hz,initial,decay);
                    var trace=TimedVisualResponse(hz,mode,origin,false);
                    if(trace[0]!=0||trace[1]<=0||trace[40]>=trace.Max()||
                        !trace.SequenceEqual(TimedVisualResponse(hz,mode,origin,true)))
                        throw new Exception("Görsel başlangıç ileri veya geri taşındı "+mode+" / "+hz);
                    for(int i=0;i<trace.Length;i++){
                        if(!(trace[i]>=0&&trace[i]<=1))throw new Exception("Görsel uyarım aralık dışında");
                        old+=Math.Abs(baseline[i]-limit[i]);updated+=Math.Abs(trace[i]-limit[i]);
                        range=Math.Max(range,Math.Abs(trace[i]-fine[i]));n++;
                    }
                }
                Console.WriteLine("    Görsel zaman · {0}, 20 kHz sınırına ortalama sapma {1:F8} → {2:F8}, hız farkı en çok {3:F8}",
                    mode,old/(27*41),updated/(27*41),range);
                if(!(updated<.01*old&&range<.00003))
                    throw new Exception("Görsel zamanlama "+mode+" / "+range);
            }
            Check(n==3321,"3.321 ölçümde yüz, hareket ve hatırlama hatası geçmiş süreye taşmıyor, okuma sıklığı sonucu değiştirmiyor");
            VisualProjectionChecks();
            OverlappingVisualDecayChecks();
            IrregularVisualChecks();
        }
        static double[] ChangingVisualHistory(double origin,int seed,out ContactLearning learned){
            var b=Fresh();var body=b.Attention.BodySense;var r=b.Attention.Recall;
            var p=new Person();b.People.Add(p);r.Enabled=true;
            var rng=new Random(seed);var levels=new double[25];var view=new FaceObservation();
            for(int k=0;k<levels.Length;k++){
                double now=origin+k*.25;
                if(k>0){
                    // The same camera history, with regular, irregular or
                    // no intermediate reads from the body clock.
                    int i=seed<0?1:seed==0?250:rng.Next(1,50);
                    while(i<250){
                        double t=origin+(k-1)*.25+i*.001;
                        At(b,t);body.Sample(b,t,true,true,view);
                        i+=seed<0?1:rng.Next(1,80);
                    }
                }
                At(b,now);b.PersonSeen=k>=2;b.VisiblePerson=k>=2?p:null;
                b.FaceArea=k>=2?.06:0;b.FaceX=k>=2?.23*Math.Sin(k*.74):0;
                b.Stress=k>=10?.35:.2;
                if(k==1||k==4||k==9||k==18)r.RecordError(p,k%2==0?.93:.32,now,1);
                view=new FaceObservation(2000+k*.25,k>=2?1:0,k>=2?1:0);
                double prior=body.Activation(now);
                body.Sample(b,now,true,true,view);
                levels[k]=body.Activation(now);
                if(prior!=levels[k])throw new Exception("Yeni görüntü geçen aralığı değiştirdi "+k);
            }
            learned=b.Mind.Senses.Contact;
            if(learned.Episodes[ContactLearning.Face]!=1||p.Engram.Tests!=4||
                !p.Contact.Weights.SequenceEqual(learned.Weights)||b.Seed!=77||b.Action!=Act.Bakiniyor)
                throw new Exception("Değişken saat ek yüz deneyimi üretti");
            return levels;
        }
        static void IrregularVisualChecks(){
            double peak=0;int n=0;
            foreach(double start in new[]{50.0,86400.3,2209032000.0}){
                ContactLearning baseline;var reference=ChangingVisualHistory(start,-1,out baseline);
                for(int seed=0;seed<64;seed++){
                    ContactLearning sample;var trace=ChangingVisualHistory(start,seed,out sample);
                    if(!baseline.Weights.SequenceEqual(sample.Weights)||!baseline.Support.SequenceEqual(sample.Support))
                        throw new Exception("Örnekleme sıklığı yüz bağlantısını değiştirdi");
                    for(int i=0;i<trace.Length;i++)peak=Math.Max(peak,Math.Abs(reference[i]-trace[i]));
                    n++;
                }
            }
            Console.WriteLine("    Değişken görsel saat · {0} geçmiş, en büyük uyarılma farkı {1:F8}",n,peak);
            Check(n==192&&peak<.00005,"192 değişken zaman dizisinde yeni görüntü geçmişi etkilemiyor ve yüz öğrenmesi aynı kalıyor");
        }
        static void VisualProjectionChecks(){
            int count=0;double worst=0;
            foreach(string mode in new[]{"face","motion","recall"})
            foreach(double origin in new[]{100.0,65535.85,2209032000.0})
            foreach(double t in new[]{.001,.01,.03,.05,.08,.10,.15,.2,.25,.3,.35,.4}){
                var b=TimedVisualOnset(mode,origin);var body=b.Attention.BodySense;
                var fine=TimedVisualOnset(mode,origin);
                for(int j=1;j<=100;j++){
                    double now=origin+t*j/100;At(fine,now);
                    fine.Attention.BodySense.Sample(fine,now,true,true,new FaceObservation(300,fine.PersonSeen?1:0,fine.PersonSeen?1:0));
                }
                double observed=body.Activation(origin+t);
                if(!(observed>0)||body.Activation(origin)!=0||body.Activation(origin-.001)!=0||
                    body.Activation(origin+.400001)!=0||body.Activation(origin+t)!=observed)
                    throw new Exception("Ölçüm dışı okuma filtreye yazıldı");
                worst=Math.Max(worst,Math.Abs(observed-fine.Attention.BodySense.Activation(origin+t)));
                body.Sample(b,origin+.41,false);body.Sample(b,origin+.45,true,true,new FaceObservation(301,0));
                if(body.Activation(origin+.45)!=0)throw new Exception("Kesintide eski etkinlik kaldı");
                count++;
            }
            Console.WriteLine("    Ara okuma · {0} dizide en yüksek fark {1:F8}",count,worst);
            Check(count==108&&worst<.00003,"İki beden ölçümü arasında okuma yeni kanıt toplamadan önceki sinyali ilerletiyor");
        }
        static void OverlappingVisualDecayChecks(){
            int count=0;double worst=0;
            foreach(int hz in new[]{10,20,60,120})
            foreach(double ratio in new[]{.5,1.2,2.0,3.0}){
                Person p;var b=WordExpectation(out p);
                var r=b.Attention.Recall;var body=b.Attention.BodySense;
                double slow=.4*r.Anticipation(150),fast=ratio*slow;
                r.RecordError(p,fast,150,1);
                var reference=PreviousVisualResponse(20000,fast,2.2,slow);
                var saved=p.Engram.ProtectedWeights;int visits=p.Engram.Encounters;
                for(int i=0;i<=4*hz;i++){
                    double now=150+i/(double)hz;At(b,now);
                    body.Sample(b,now,true);
                    if(i%(hz/10)==0)worst=Math.Max(worst,Math.Abs(body.Activation(now)-reference[i/(hz/10)]));
                }
                if(body.Activation(154.05)<=0||p.Engram.ProtectedWeights!=saved||
                    p.Engram.Encounters!=visits||p.Engram.Tests!=1||p.SoundLinks.Single().Probes!=0)
                    throw new Exception("Hatırlama akışı kendi kendini eğitti");
                r.Enabled=false;
                if(body.Activation(154)!=0||body.Activation(154.1)!=0)
                    throw new Exception("Oturumu biten hatırlama yeniden okundu");
                r.Enabled=true;body.Sample(b,154.1,true);
                if(body.Activation(154.2)!=0)throw new Exception("Yeni oturuma taşınan hata");
                count++;
            }
            Check(count==16&&worst<.001,"Hızlı tahmin hatası ile uzun beklenti sönümleri ayrılıyor, geri çağırma kapanınca ara okuma siliniyor");
        }
    }
}
