using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static byte[] SequenceShape(int a,int b,int c){
            return PeerCall.FromSpectrum(PhasePattern(new[]{4*a,4*a,4*a,4*b,4*b,4*b,4*c,4*c,4*c}));
        }
        static PeerListening SequenceClip(double end,double? device=null){
            var clip=new PeerListening{Start=end-.25,At=end};
            if(device.HasValue)clip.DeviceTime=new WordClock(device.Value,0,0,.25);
            return clip;
        }
        static CallTransition.Trial? SequencePair(CallTransition model,int n,byte[] before,byte[] after){
            model.Interrupt();
            double t=3*n+1;
            model.Observe(SequenceClip(t),before,t+.1);
            model.Observe(SequenceClip(t+.75),after,t+.85);
            return model.Latest;
        }

        static void CallTransitionChecks(){
            var up=SequenceShape(2,4,6);var down=SequenceShape(6,4,2);
            var low=SequenceShape(8,8,8);var high=SequenceShape(10,10,10);
            var model=new CallTransition();
            var first=SequencePair(model,0,up,low);
            var second=SequencePair(model,1,down,high).Value;
            var third=SequencePair(model,2,up,low).Value;
            double wrong=1/1.95;
            Check(!first.HasValue&&second.Prior==1&&Math.Abs(second.Error-1)<1e-12&&
                third.Prior==2&&Math.Abs(third.OrderShare)<1e-12&&Math.Abs(third.Error-wrong)<1e-12&&
                Math.Abs(third.OrderedError-wrong*(2/1.95+1)/3)<1e-12&&third.OrderedError<third.FlatError,
                "Sıra bilgisi iki ucu ayırıyor, yeni sonucun kazancı yalnız sonraki tahmine geçiyor");
            double at=third.At;
            Check(model.Current(at+8).HasValue&&!model.Current(at+8+SampleTime).HasValue&&
                !model.Current(at-SampleTime).HasValue,"Ses dizisi yalnız güncel bir karşılaştırmayı gösteriyor");
            model.Clear();
            Check(model.Pairs==0&&!model.Current(at).HasValue&&!SequencePair(model,3,up,low).HasValue,
                "Oturum sıfırlandığında önceki dağılımlar ve bekleyen tahmin siliniyor");

            int edges=0;
            foreach(double delay in new[]{-SampleTime,0,SampleTime})
            foreach(double origin in new[]{100.125,3000000.25})
            foreach(bool delayedPrediction in new[]{false,true}){
                model.Clear();
                double ready=origin+.5+delay;
                int reads=0;
                model.Observe(SequenceClip(1,origin),up,1.1,()=>++reads==1&&delayedPrediction?origin+.1:ready);
                model.Observe(SequenceClip(2,origin+.75),low,2.1,()=>origin+1);
                if(model.Pairs!=(delay<=0?1:0))throw new Exception("Tahmin saati "+delay);
                edges++;
            }
            Check(edges==12,"Aygıt saatinde tahmin biterken sonraki ses başlamışsa bir örnek bile gözden kaçmıyor");
            int invalid=0;
            foreach(double bad in new[]{double.NaN,double.PositiveInfinity,9.99,18+SampleTime}){
                model.Clear();
                model.Observe(SequenceClip(1,9),up,1.1,()=>9.1);
                model.Observe(SequenceClip(2,10),low,2.1,()=>bad);
                model.Observe(SequenceClip(3,11),up,3.1,()=>11.1);
                if(model.Pairs==0)invalid++;
            }
            Check(invalid==4,"Bozuk veya geç teslim saati belleği iki yönde de beslemiyor");
            model.Clear();
            model.Observe(SequenceClip(1),up,1.1);
            model.Observe(SequenceClip(1),down,1.2);
            model.Observe(SequenceClip(.75),down,1.3);
            model.Observe(SequenceClip(9.25),low,9.3);
            model.Observe(SequenceClip(17.5+SampleTime),up,17.6);
            model.Observe(SequenceClip(17.7),high,17.8);
            model.Observe(SequenceClip(18,900),low,18.1,()=>900.1);
            model.Observe(SequenceClip(19),up,19.1);
            var missing=(byte[])high.Clone();
            Array.Clear(missing,PeerCall.Bands,PeerCall.Bands);
            model.Observe(SequenceClip(20),missing,20.1);
            model.Observe(SequenceClip(21),down,21.1);
            Check(model.Pairs==1&&!model.Latest.HasValue,
                "Sekiz saniye dahil, tekrar, eski kesit, fazla ara, örtüşme, saat değişimi ve boş üçte bir hariç");
            // The control and the ordered estimate coincide if every
            // input has three identical thirds, even with varying levels.
            model.Clear();
            double spread=0;
            for(int n=0;n<80;n++){
                int k=n%3+2;
                var tone=SequenceShape(k,k,k);
                tone[k]=(byte)(239+n%16);
                var t=SequencePair(model,n,tone,k==2?up:down);
                if(n>0)spread=Math.Max(spread,Math.Abs(t.Value.OrderedError-t.Value.FlatError));
            }
            Check(spread<1e-12,"Bölümler eşitse kodlama düzeyi değişse bile sıranın yapay kazancı yok");
            SequenceReference();
            SequenceReading(up,low);
            CallTransitionStudy();
            CallShiftChecks();
            CallSpacingChecks();
            CallLengthChecks();
        }

        // Recompute each estimate from the entire synthetic history.
        // Destroy order before fitting the control, independently of the
        // production shortcut that pools the fitted rows at readout.
        static double[] SequenceVector(byte[] code,bool collapse){
            var v=new double[36];
            for(int i=0;i<36;i++)v[i]=code[i]/code.Skip(i/12*12).Take(12).Sum(x=>(double)x);
            if(collapse)for(int b=0;b<12;b++)v[b]=v[b+12]=v[b+24]=(v[b]+v[b+12]+v[b+24])/3;
            return v;
        }
        static double[] SequenceEstimate(List<double[]> history,List<double[]> ends,double[] query,double[] mean){
            var output=new double[36];
            for(int i=0;i<36;i++){
                if(query[i]==0)continue;
                double amount=1;
                var row=(double[])mean.Clone();
                for(int k=0;k<ends.Count;k++){
                    double value=history[k][i]*Math.Pow(.95,ends.Count-1-k);
                    amount+=value;
                    for(int j=0;j<36;j++)row[j]+=value*ends[k][j];
                }
                for(int j=0;j<36;j++)output[j]+=query[i]/3*row[j]/amount;
            }
            return output;
        }
        static void SequenceReference(){
            var model=new CallTransition();
            var full=new List<double[]>();var pooled=new List<double[]>();var ends=new List<double[]>();
            var residual=new List<double>();var energy=new List<double>();
            var rng=new Random(92327);
            double worst=0;
            for(int n=0;n<64;n++){
                byte[] x=PeerCall.FromSpectrum(PhasePattern(Enumerable.Range(0,7+n%9).Select(i=>rng.Next(8,47)).ToArray(),n+1));
                byte[] y=PeerCall.FromSpectrum(PhasePattern(Enumerable.Range(0,11+n%13).Select(i=>rng.Next(8,47)).ToArray(),n+4));
                var trial=SequencePair(model,n,x,y);
                var a=SequenceVector(x,false);var b=SequenceVector(x,true);var z=SequenceVector(y,false);
                if(n>0){
                    var t=trial.Value;
                    double w=0;
                    var mean=new double[36];
                    for(int i=0;i<n;i++){
                        double mult=Math.Pow(.95,n-1-i);w+=mult;
                        for(int j=0;j<36;j++)mean[j]+=mult*ends[i][j];
                    }
                    for(int j=0;j<36;j++)mean[j]/=w;
                    var f=SequenceEstimate(full,ends,a,mean);var p=SequenceEstimate(pooled,ends,b,mean);
                    double blend=Math.Min(1,Math.Max(0,residual.Select((v,i)=>v*Math.Pow(.95,n-2-i)).Sum()/
                        (.0001+energy.Select((v,i)=>v*Math.Pow(.95,n-2-i)).Sum())));
                    var output=f.Zip(p,(u,v)=>blend*u+(1-blend)*v).ToArray();
                    Func<double[],double> loss=q=>q.Zip(z,(u,v)=>Math.Abs(u-v)).Sum()/6;
                    worst=new[]{worst,Math.Abs(blend-t.OrderShare),Math.Abs(loss(mean)-t.MeanError),
                        Math.Abs(loss(f)-t.OrderedError),Math.Abs(loss(p)-t.FlatError),Math.Abs(loss(output)-t.Error)}.Max();
                    residual.Add(Enumerable.Range(0,36).Sum(i=>(z[i]-p[i])*(f[i]-p[i])));
                    energy.Add(f.Zip(p,(u,v)=>(u-v)*(u-v)).Sum());
                }
                full.Add(a);pooled.Add(b);ends.Add(z);
                Array.Clear(x,0,x.Length);Array.Clear(y,0,y.Length);
            }
            Check(worst<1e-10,"63 ayrı tahmin tüm geçmişten bağımsız hesapla uyuşuyor · en büyük fark "+worst);
        }
        static void SequenceReading(byte[] before,byte[] after){
            var b=Fresh();var f=b.Attention.Flock;var empty=new PeerTrack[0];
            At(b,100);f.Attend(b,empty);
            int seed=b.Seed;var action=b.Action;var intention=b.Mind.Intention;int focus=f.Focus;
            for(int i=0;i<5;i++){
                double t=101+i;
                At(b,t);f.Attend(b,empty);
                var exposure=f.Listening(b,new WordClock(t,0,0,.25));
                f.Heard(b,exposure,i%2==0?before:after);
                f.Heard(b,exposure,after);
            }
            var stamp=CameraEpoch;
            Func<bool,bool,bool,string> read=(listen,watch,covered)=>CareReading.Read(b,stamp,new CareSignals(),
                true,listen,stamp,0,watch,covered,stamp,0).CallLearning;
            Check(f.Sequence.Pairs==4&&f.Sequence.Triples==3&&f.Sequence.Timed==2&&
                read(true,true,false).Contains("Önceki 3 ses çifti")&&
                read(true,true,false).Contains("Önceki 2 ses üçlüsü")&&
                read(true,true,false).Contains("Son iki başlangıç aralığı")&&
                !read(true,true,false).Contains("Önceki iki kesitin süresi")&&
                !read(true,true,false).Contains("kesit payı")&&
                read(false,true,false)==""&&read(true,false,false)==""&&read(true,true,true)==""&&
                seed==b.Seed&&action==b.Action&&intention==b.Mind.Intention&&focus==f.Focus,
                "Aynı örnekler ikinci kez öğrenilmiyor, salt okunur gösterge güncel izin ve görünüm gerektiriyor");
            At(b,105.1);f.Attend(b,empty,2);
            At(b,105.2);f.Attend(b,empty);
            At(b,106);f.Attend(b,empty);
            f.Heard(b,f.Listening(b,new WordClock(106,0,0,.25)),after);
            Check(f.Sequence.Pairs==4&&f.Sequence.Triples==3&&f.Sequence.Timed==2&&read(true,true,false)=="",
                "Belirsiz görüntünün iki yanındaki sesler bağlanmıyor");
            f.Clear();
            Check(f.Sequence.Pairs==0&&f.Sequence.Triples==0&&f.Sequence.Timed==0,
                "Algı temizlendiğinde geçiş belleği de temizleniyor");
            At(b,107);f.Attend(b,empty);
            for(int i=0;i<32;i++){
                double length=i%3==0?.125:i%3==1?.5:.25;
                double t=108+i+length;
                At(b,t);f.Attend(b,empty);
                var exposure=f.Listening(b,new WordClock(t,0,0,length));
                f.Heard(b,exposure,i%2==0?before:after);
                f.Heard(b,exposure,before);
            }
            string line=read(true,true,false);
            Check(f.Sequence.Timed==29&&line.Contains("Önceki iki kesitin süresi")&&
                !line.Contains("Süre değişiminin büyüklüğü")&&
                read(true,true,false)==line&&read(false,true,false)==""&&read(true,false,false)==""&&
                read(true,true,true)==""&&seed==b.Seed&&action==b.Action&&intention==b.Mind.Intention&&focus==f.Focus,
                "Süre katkısı yalnız geçerli izinlerle görünüyor. Okumalar, tekrarlar ve tahminler kararı değiştirmiyor");
            var rng=new Random(498);
            for(int i=32;i<64;i++){
                double length=rng.Next(2)==0?.125:.5;
                double t=108+i+length;
                At(b,t);f.Attend(b,empty);
                var exposure=f.Listening(b,new WordClock(t,0,0,length));
                f.Heard(b,exposure,i%2==0?before:after);
                f.Heard(b,exposure,after);
            }
            line=read(true,true,false);
            Check(f.Sequence.Timed==61&&line.Contains("Süre değişiminin büyüklüğü")&&
                read(true,true,false)==line&&read(false,true,false)==""&&read(true,false,false)==""&&
                read(true,true,true)==""&&seed==b.Seed&&action==b.Action&&intention==b.Mind.Intention&&focus==f.Focus,
                "Süre değişiminin büyüklüğü için ek bilgi geldiğinde yalnızca izinli gözlem güncelleniyor");
            Check(line.Contains("Önceki aralıkta kesit payı")&&f.Sequence.Latest.Value.Shift.Value.Fill.HasValue,
                "Önceki sesin aralık içindeki payı yalnızca ayrı bilgi taşıdığında aynı salt okunur alanda görünüyor");
        }
    }
}
