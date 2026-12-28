using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void ContactRecoveryChecks(){
            var full=new ContactHistory();var split=new ContactHistory();var partial=new ContactHistory();
            foreach(double outcome in new[]{.6,-.4}){
                full.Learn(0,1,outcome,0,.2,.1);
                split.Learn(0,.5,outcome,0,.2,.1);
                split.Learn(1,.5,outcome,0,.2,.1);
                partial.Learn(0,.75,outcome,0,.2,.1);
                partial.Learn(1,.25,outcome,0,.2,.1);
            }
            Check(Near(full.SlowLoss[0],.3)&&Near(split.SlowLoss[0],.3)&&Near(split.RecentLoss[1],.3)&&
                Near(partial.SlowLoss[0],.3)&&Near(partial.SlowLoss[1],.1)&&Near(partial.RecentLoss[1],.1)&&
                full.Valid(2,1,0,0)&&split.Valid(2,1,1,0)&&partial.Valid(2,1,1,0),
                "İki tahmin aynı sonuçla puanlanıyor, kısmi hız katkısı baskın kanala oranlanıyor");
            Check(Near(full.RecentMass[0],.84)&&Near(split.RecentMass[0],.51)&&Near(split.RecentMass[1],.51)&&
                Near(split.Mass[0],1-.975*.975)&&Near(split.Mass[1],split.Mass[0])&&
                split.Mass[2]==0&&split.RecentMass[2]==0&&split.RecentLoss[2]==0&&split.SlowLoss[2]==0,
                "Hata puanlarının süresi değişirken geçmişe yalnız gerçek etkinlik payı yazılıyor");

            double tie=RecoveryGain(.25,.25,.2),won=RecoveryGain(.3,.1,.2),lost=RecoveryGain(.1,.3,.2);
            Check(Near(tie,RecoveryGain(0,0,.2))&&Near(won,RecoveryGain(.15,.05,.2))&&
                Near(lost,RecoveryGain(.05,.15,.2))&&lost>0&&lost<tie&&tie<won&&won<=.5&&
                RecoveryGain(.3,0,.0001)<=.00030001,
                "İki geçmişin hata oranı ölçekten bağımsız, yeni iz yanıldığında etkisi küçülüyor");
            CompareContactRecovery();
        }

        static double RecoveryGain(double slow,double recent,double step){
            // Isolate paired loss from the independent residual correction.
            var h=new ContactHistory();
            h.Mass[1]=.9;h.Concentration[1]=.1;h.Spread[1]=.36;h.RecentMass[1]=1;
            h.SlowLoss[1]=slow;h.RecentLoss[1]=recent;
            if(!h.Valid(80,0,1,0))throw new Exception("Geçersiz karşılaştırma geçmişi");
            return h.Learn(1,1,.6,0,step,step);
        }

        static void CompareContactRecovery(){
            // Replay the same sequences at each speed. Score each forecast
            // before learning the outcome. The delay is measured only here.
            double minDelay=double.MaxValue,maxDelay=0,noise=0,after=0;
            int samples=0,peaks=0;
            foreach(double speed in new[]{0,.125,.25,.375,.5,.625,.75,.875,1.0}){
                int delay=0;
                for(int seed=1;seed<=64;seed++){
                    var rng=new Random(12269*seed);
                    int site=seed%ContactLearning.Count;
                    var m=new ContactLearning();
                    double sign=(seed/8)%2==0?1:-1;
                    int first=-1,run=0;
                    for(int j=-128;j<32;j++){
                        double p=sign*m.Expected(site,speed);
                        if(j>=-64&&j<0){
                            noise+=p*p;
                            if(Math.Abs(p)>.3)peaks++;
                        }
                        if(j>=0){
                            if(j>=4&&j<12)after+=(p-.6)*(p-.6);
                            run=p>=.3?run+1:0;
                            if(run==3&&first<0)first=j-2;
                        }
                        double outcome=j<0&&rng.Next(2)==0?-.6:.6;
                        m.Learn(site,speed,sign*(outcome+.2*(rng.NextDouble()-.5)),1);
                    }
                    if(first<0||m.Episodes.Sum()!=160||!m.Valid())throw new Exception("Geçersiz geçiş");
                    delay+=first;samples++;
                }
                minDelay=Math.Min(minDelay,delay/64.0);
                maxDelay=Math.Max(maxDelay,delay/64.0);
            }
            Console.WriteLine("    Yeniden öğrenme · {0} dizi · gecikme {1:F3}–{2:F3} · gürültü {3:F6}, büyük sapma {4} · 5–12 {5:F6}",
                samples,minDelay,maxDelay,noise/(64*samples),peaks,after/(8*samples));
            Check(samples==576&&maxDelay-minDelay<.8&&maxDelay<6.9&&after/(8*samples)<.075,
                "Çelişkili geçmişten tutarlı sonuca geçişte uyum süresi dokuz hızda birbirine yakın");
            Check(noise/(64*samples)<.012&&peaks<.02*64*samples,
                "Daha hızlı karşılaştırma sırasında rastgele sonuçlarda hem ortalama hem büyük sapmalar sınırlı");
        }
    }
}
