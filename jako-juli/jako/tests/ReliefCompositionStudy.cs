using System;

namespace Tunek
{
    public static partial class Checks
    {
        enum MixCase { Stable, Recombine, Reversed, Lost, Independent, Total, Fixed, Quadratic }
        // Six squared drives form three equal and opposite pairs. A new
        // combination changes only the split, not the sum. All resulting
        // loads can be realised with six bounded drives at the endpoint.
        static void MixSeries(MixCase mode){
            const int seed=6803274,runs=64,train=192,test=128;
            int wins=0,supported=0,weak=0,strong=0;
            double prior=0,now=0,weight=0,early=0,late=0,full=0;
            for(int run=0;run<runs;run++){
                var h=new ReliefHistory();
                var levels=new Random(seed+run);var parts=new Random(seed+120913+run);
                var noise=new Random(seed+17917+run);
                double difference=0;
                for(int i=0;i<train+test;i++){
                    bool after=i>=train;
                    double v=2*levels.NextDouble()-1,mean=.35+.13*v;
                    var drives=new double[6];double contrast=0;
                    for(int j=0;j<3;j++){
                        double offset=.16*(2*parts.NextDouble()-1);
                        if(mode==MixCase.Fixed)offset=mean*(j-1)/3;
                        if(mode==MixCase.Quadratic)offset=.12*v*v*(j-1);
                        if(mode==MixCase.Recombine&&(after?j==i%3:j!=i%3))offset=0;
                        drives[2*j]=Math.Sqrt(mean+offset);drives[2*j+1]=Math.Sqrt(mean-offset);
                        contrast+=(j==0?1:j==1?-.7:.5)*offset;
                    }
                    double level=.1*v;
                    double magnitude=mode==MixCase.Independent||mode==MixCase.Lost&&after?0:
                        mode==MixCase.Reversed&&after?-1:1;
                    double raw=level+magnitude*contrast+.12*(2*noise.NextDouble()-1);
                    if(mode==MixCase.Total)raw=level+.15*v*v+.12*(2*noise.NextDouble()-1);
                    if(6*mean-raw<0||6*mean-raw>6)throw new Exception("Unreachable body state");
                    double at=3*i;
                    h.Open(SoundCue,at,at+1,drives);
                    var p=h.Pending;
                    if((mode==MixCase.Fixed||mode==MixCase.Quadratic)&&p.GetValueOrDefault().Mix.HasValue)
                        throw new Exception("A fixed function of total load supplied new evidence");
                    h.Observe(at+2,raw,.85);
                    if(!after)continue;
                    var f=p.Value;var mix=f.Mix;
                    double start=f.Expected.Adaptive,end=start,candidate=start;
                    if(mix.HasValue){
                        var m=mix.Value;
                        start=m.Baseline;end=m.Combined;candidate=m.Candidate;weight+=m.Share;
                        if(m.Comparable)supported++;
                        if(m.Share<.25)weak++;
                        if(m.Share>.75)strong++;
                    }
                    double y=Math.Tanh(raw);
                    double a=(start-y)*(start-y),b=(end-y)*(end-y);
                    prior+=a;now+=b;full+=(candidate-y)*(candidate-y);difference+=a-b;
                    if(i<train+16)early+=a-b;
                    if(i>=train+test-16)late+=a-b;
                }
                if(difference>1e-10)wins++;
            }
            int n=runs*test;
            Console.WriteLine("    Profile {0} n {1} supported {2} weak/strong {3}/{4} base {5:F7} full {6:F7} blend {7:F7} wins {8} share {9:F5} early/late gain {10:F6}/{11:F6}",
                mode,n,supported,weak,strong,prior/n,full/n,now/n,wins,weight/n,early/(16*runs),late/(16*runs));
            if(mode==MixCase.Fixed||mode==MixCase.Quadratic)
                Check(prior==now&&supported==0,mode+" · Toplam yük dağılımı da açıklıyorsa ek karşılaştırma yapılmıyor");
            else if(mode==MixCase.Stable||mode==MixCase.Recombine||mode==MixCase.Reversed)
                Check(supported>n*.90&&wins>runs*.8&&now<prior&&late>0,
                    mode+" · Başlangıç yükü aynı olsa da dağılım öğrenilebiliyor. Sonraki ortalama hata bu dizide düşüyor");
            else Check(weak>strong&&now<full,mode+" · Dağılım destek bulamadığında tam düzeltme yerine küçük ağırlık kullanılıyor");
        }
        // Two independent copies receive identical histories. Freeze a
        // single new combination per copy. Neither test outcome is seen.
        // Mirroring the split preserves total load and previous relief.
        static void FirstCombination(){
            int n=0,supported=0,closer=0,ordered=0;
            double prior=0,mixed=0,reverse=0;
            for(int run=0;run<192;run++){
                var a=new ReliefHistory();var b=new ReliefHistory();
                var rng=new Random(9872144+run);var drives=new double[6];
                for(int i=0;i<=192;i++){
                    bool query=i==192;
                    double mean=.24+.22*rng.NextDouble();
                    double baseLine=.08*(mean-.35),contrast=0;
                    for(int j=0;j<3;j++){
                        bool vary=query?j!=run%3:j==i%3;
                        double offset=vary?.15*(2*rng.NextDouble()-1):0;
                        drives[2*j]=Math.Sqrt(mean+offset);drives[2*j+1]=Math.Sqrt(mean-offset);
                        contrast+=(j==0?.9:j==1?-.6:.4)*offset;
                    }
                    double at=3*i;
                    a.Open(SoundCue,at,at+1,drives);
                    if(query)for(int j=0;j<6;j+=2){
                        double first=drives[j];drives[j]=drives[j+1];drives[j+1]=first;
                    }
                    b.Open(SoundCue,at,at+1,drives);
                    if(!query){
                        double raw=baseLine+contrast+.09*(rng.NextDouble()-.5);
                        a.Observe(at+2,raw,.85);b.Observe(at+2,raw,.85);
                        continue;
                    }
                    var firstFit=a.Pending.Value;var secondFit=b.Pending.Value;
                    double old=firstFit.Expected.Adaptive;
                    if(!NearToe(old,secondFit.Expected.Adaptive))throw new Exception("Different initial totals");
                    double x=old,y=old;
                    if(firstFit.Mix.GetValueOrDefault().Comparable&&secondFit.Mix.GetValueOrDefault().Comparable){
                        supported++;x=firstFit.Mix.Value.Combined;y=secondFit.Mix.Value.Combined;
                    }
                    double u=Math.Tanh(baseLine+contrast),v=Math.Tanh(baseLine-contrast);
                    double p=.5*(Math.Pow(u-old,2)+Math.Pow(v-old,2));
                    double q=.5*(Math.Pow(u-x,2)+Math.Pow(v-y,2));
                    prior+=p;mixed+=q;reverse+=.5*(Math.Pow(v-x,2)+Math.Pow(u-y,2));
                    if(q<p)closer++;
                    if((x-y)*(u-v)>0)ordered++;
                    n++;
                }
            }
            Console.WriteLine("    Profile first {0} supported {1} closer {2} ordered {3} base {4:F7} blend {5:F7} reversed {6:F7}",
                n,supported,closer,ordered,prior/n,mixed/n,reverse/n);
            Check(n==192&&supported>160&&closer>n/2&&ordered>n/2&&mixed<prior&&reverse>prior,
                "Yeni iki bileşen birlikte ilk kez görülürken tahminler farklılaşabiliyor. Sonuç ilişkisi ters çevrilince bu bilgi yanıltıyor");
        }
        static void ReliefCompositionStudy(){
            FirstCombination();
            foreach(MixCase mode in Enum.GetValues(typeof(MixCase)))MixSeries(mode);
        }
    }
}
