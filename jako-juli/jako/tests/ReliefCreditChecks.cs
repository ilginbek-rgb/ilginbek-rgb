using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Repeat one row with fractional credit. A second channel sets
        // the same predecessor on every presentation. Only the four
        // unblended fits have identical inputs. The error estimates see
        // new interim predictions, so need not agree across repetitions.
        static void CreditPartition(){
            int compared=0;
            double worst=0;
            foreach(int count in new[]{2,10,100}){
                var whole=new ReliefHistory();var parts=new ReliefHistory();
                var rng=new Random(281834);
                for(int i=0;i<80;i++){
                    double x=.12+.48*rng.NextDouble();
                    double previous=.3*(rng.NextDouble()-.5);
                    double raw=.2*(x-.35)-.5*previous+.12*(rng.NextDouble()-.5);
                    var drives=new[]{Math.Sqrt(x),.5,.4,.7,.5,.5};
                    ReliefHistory.Prediction? reference=null;
                    for(int j=0;j<=count;j++){
                        double t=(i*(count+1)+j)*6;
                        var h=j==0?whole:parts;
                        h.Open(FaceCue,t,t+1,drives);h.Observe(t+2,previous,1);
                        h.Open(SoundCue,t+3,t+4,drives);
                        if(j==0)reference=h.Pending;
                        if(j==1){
                            if(h.Pending.HasValue!=reference.HasValue)
                                throw new Exception("Partition changed readiness");
                            if(reference.HasValue){
                                var a=reference.Value.Expected;var b=h.Pending.Value.Expected;
                                foreach(double d in new[]{a.Mean-b.Mean,a.Start-b.Start,a.Previous-b.Previous,a.Both-b.Both})
                                    worst=Math.Max(worst,Math.Abs(d));
                                compared++;
                            }
                        }
                        h.Observe(t+5,raw,j==0?1:1.0/count);
                    }
                }
            }
            Console.WriteLine("    Credit partitions {0} worst {1:E6}",compared,worst);
            Check(compared==219&&worst<1e-10,
                "Aynı kanıt 2, 10 veya 100 parçaya bölündüğünde dört temel tahmin ve yeterli kanıta ulaşma zamanı korunuyor");

            var history=new ReliefHistory();
            var constant=new[]{.3,.3,.3,.5,.5,.5};
            int first=-1;
            for(int i=0;i<320;i++){
                history.Open(SoundCue,3*i,3*i+1,constant);
                if(history.Pending.HasValue){
                    if(first<0)first=i;
                    if(!NearToe(history.Pending.Value.Expected.Mean,Math.Tanh(.1)))
                        throw new Exception("Tiny first credit poisoned the fit");
                }
                history.Observe(3*i+2,.1,i<=200?1e-20:.1);
            }
            Check(first>260&&first<266,
                "İlk çok küçük ağırlık hesabı bozmuyor. İki yüz zayıf kayıt tek başına yeterli sayılmıyor");
        }

        // Test an unchanged link, a reversal and an irrelevant split on
        // the same random draws. No test outcome enters its own forecast.
        static void CreditSeries(int seed,int pattern,double initial,double later){
            const int runs=64,train=320,test=192;
            double plain=0,mixed=0,early=0,late=0,share=0;
            double revised=0,first=0,last=0,recentShare=0;
            int improved=0,worse=0;
            int comparable=0,available=0,wins=0;
            for(int run=0;run<runs;run++){
                var h=new ReliefHistory();
                var rng=new Random(seed+run);
                double improvement=0,change=0;
                for(int i=0;i<train+test;i++){
                    double level=.28+.18*rng.NextDouble(),x=.15*(2*rng.NextDouble()-1);
                    double[] drives={Math.Sqrt(level+x),Math.Sqrt(level-x),.5,.4,.7,.5};
                    double t=3*i;
                    h.Open(SoundCue,t,t+1,drives);
                    var before=h.Pending;
                    bool after=i>=train;
                    double factor=pattern==0?0:after?pattern:1;
                    double raw=.8*(level-.37)+factor*x+.11*(2*rng.NextDouble()-1);
                    h.Observe(t+2,raw,after?later:initial);
                    if(!after)continue;
                    var p=before.Value;
                    double a=p.Expected.Adaptive,b=a,c=a;
                    if(p.Mix.HasValue){
                        var m=p.Mix.Value;
                        a=m.Baseline;b=m.Combined;share+=m.Share;
                        c=m.Revised;recentShare+=m.RecentShare;
                        if(m.Comparable)comparable++;
                        if(m.Share>0)available++;
                    }
                    double y=Math.Tanh(raw);
                    double loss=(b-y)*(b-y),prior=(a-y)*(a-y);
                    mixed+=loss;plain+=prior;improvement+=prior-loss;
                    double updated=(c-y)*(c-y);
                    revised+=updated;change+=loss-updated;
                    if(i<train+32){early+=loss;first+=updated;}
                    if(i>=train+test-32){late+=loss;last+=updated;}
                }
                if(improvement>1e-10)wins++;
                if(change>1e-10)improved++;
                if(change< -1e-10)worse++;
            }
            int n=runs*test;
            Console.WriteLine("    Recent {0} sign {1} {2}/{3} prior {4:F8} revised {5:F8} early {6:F8}/{7:F8} late {8:F8}/{9:F8} share {10:F6} wins {11} worse {12}",
                seed,pattern,initial,later,mixed/n,revised/n,early/(32*runs),first/(32*runs),
                late/(32*runs),last/(32*runs),recentShare/n,improved,worse);
            Console.WriteLine("    Credit run {0} sign {1} {2}/{3} n {4} supported {5} active {6} base {7:F7} blend {8:F7} early {9:F7} late {10:F7} mean {11:F5} wins {12}",
                seed,pattern,initial,later,n,comparable,available,plain/n,mixed/n,early/(32*runs),late/(32*runs),share/n,wins);
            if(comparable<n*.95||!(mixed>=0&&plain>=0))throw new Exception("Missing weighted forecasts");
            if(pattern<0)Check(revised<mixed&&improved>runs/2&&last<first,
                "İlişki değişince son deneyimleri de kullanan tahmin daha çok dizide daha az hata yapıyor");
            else Check(recentShare/n<.05&&revised<mixed*1.02,
                "Sabit veya ilgisiz bir örüntüde hızlı tahminin katkısı sınırlı kalıyor");
            if(pattern==1)Check(wins>=60&&mixed<plain*.6,
                "Düşük ağırlıklı tutarlı deneyimler zamanla yük dağılımını tahmine katıyor");
            else if(pattern==0)Check(share/n<.05&&mixed<plain*1.01,
                "Sonuçla ilgisiz dağılım sürekli tekrar edilse bile az ağırlık alıyor");
            else if(later==1)Check(wins>=60&&mixed<plain&&late<early,
                "İlişki tersine döndüğünde güçlü yeni kanıt tahmini yeniden yönlendiriyor");
            else Check(late<early&&share/n<.25,
                "İlişki tersine döndüğünde zayıf yeni kanıt eski katkıyı azaltıyor");
        }
        static void CreditStudy(){
            foreach(int seed in new[]{2011703,6298540,7842169}){
                foreach(int pattern in new[]{1,-1,0})CreditSeries(seed,pattern,.1,.1);
                CreditSeries(seed,-1,.1,1);
                CreditSeries(seed,-1,1,.1);
            }
            // Separate from the pilot histories. Include stable and
            // unrelated outcomes at full as well as fractional credit.
            foreach(int seed in new[]{4791356,9270441}){
                foreach(int pattern in new[]{1,-1,0}){
                    CreditSeries(seed,pattern,.1,.1);
                    CreditSeries(seed,pattern,1,1);
                }
                CreditSeries(seed,-1,.1,1);
                CreditSeries(seed,-1,1,.1);
            }
        }
    }
}
