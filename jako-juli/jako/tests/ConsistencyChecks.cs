using System;

namespace Tunek
{
    public static partial class Checks
    {
        static void ConsistencyChecks(){
            OmissionChecks();
            TimedGainChecks();
            OffsetStudy();
            WeightedConsistency();
            ConsistencySupport();
            ConsistencyReversal();
            ConsistencyContext();
        }
        // An onset is held for 100 ms to disambiguate coincident senses.
        // A later outcome can shape the next transition, not the held one.
        static double[] TimedGainTrial(int cue,double shift,bool changeRate,bool duplicate,bool ambiguous){
            var c=new SensoryCircuit();var seq=new SensoryTrace();
            int next=(cue+1)%SensoryCircuit.Channels,third=(cue+2)%SensoryCircuit.Channels;
            for(int i=0;i<8;i++)c.Affect.Observe(cue,.85,i+1,1,1);
            seq.Sample(c,10,0,1);seq.Sample(c,10.1,1<<cue,1);seq.Sample(c,10.3,0,1);
            if(shift<0)c.Affect.Observe(cue,-1.3,10.5+shift,.9,1);
            seq.Sample(c,10.5,1<<next,1);
            if(duplicate)seq.Sample(c,10.5,1<<next,1.7);
            if(shift>=0&&shift<.1)c.Affect.Observe(cue,-1.3,10.5+shift,.9,1);
            if(ambiguous)seq.Sample(c,10.56,1<<third,1);
            seq.Sample(c,10.6,0,changeRate?.6:1);
            if(shift>=.1&&shift<1)c.Affect.Observe(cue,-1.3,10.5+shift,.9,1);
            if(ambiguous){
                if(c.Paths.Count!=0)throw new Exception("Ortak zaman aralığı yönlü bağ oluşturdu");
                return null;
            }
            seq.Sample(c,10.8,0,1);seq.Sample(c,11.0,1<<third,1);seq.Sample(c,11.15,0,1);
            if(!c.Valid()||c.Find(-1,cue).Trials!=1||c.Find(-1,next).Trials!=1)
                throw new Exception("Sinyal sayısı değişti");
            return new[]{c.Find(-1,cue).Weights[next],c.Find(-1,next).Weights[third]};
        }
        static void TimedGainChecks(){
            int trials=0,changed=0,rateErrors=0,prior=0,later=0;double largest=0;
            for(int cue=0;cue<SensoryCircuit.Channels;cue++){
                var baseline=TimedGainTrial(cue,2,false,false,false);
                var before=TimedGainTrial(cue,-.01,false,false,false);
                if(!Near(baseline[0],before[0]))prior++;
                foreach(double time in new[]{0.0,.001,.025,.05,.099,.101})
                foreach(bool duplicate in new[]{false,true}){
                    var a=TimedGainTrial(cue,time,false,duplicate,false);
                    var b=TimedGainTrial(cue,time,true,duplicate,false);
                    double d=Math.Abs(a[0]-baseline[0]);largest=Math.Max(largest,d);
                    if(!Near(a[0],baseline[0]))changed++;
                    if(!Near(a[0],b[0]))rateErrors++;
                    if(!Near(a[1],baseline[1]))later++;
                    TimedGainTrial(cue,time,false,duplicate,true);trials++;
                }
            }
            Console.WriteLine("    Duyu zamanı · {0} dizi, geç etki {1}, hız farkı {2}, önce {3}, sonra {4}, en büyük {5:F7}",
                trials,changed,rateErrors,prior,later,largest);
            Check(trials==120&&changed==0&&rateErrors==0&&prior==10&&later==120,
                "Bekleyen duyumun öğrenme gücü ilk gözlemde belirleniyor, sonraki değişim yalnız yeni bağlantıya ulaşıyor");
        }
        static void ConsistencySupport(){
            var sparse=OffsetOutcomes(1,.02,0,0);
            var established=OffsetOutcomes(48,1,0,0);
            double first=sparse.Gain(SoundCue,1),later=established.Gain(SoundCue,95);
            Check(first>.99999&&first<=1&&later<.85&&sparse.Gain(FaceCue,1)==1,
                "Tek zayıf gözlem yeni öğrenmeyi köreltmiyor, biriken düzenli kanıt etkili oluyor");
            var positive=OffsetOutcomes(8,.6,.65,0);
            var negative=OffsetOutcomes(8,.6,-.65,0);
            double memory=positive.Mean[SoundCue],support=positive.Evidence[SoundCue];
            for(int i=0;i<1000;i++)positive.Gain(SoundCue,16+i);
            Check(memory>.3&&Near(negative.Mean[SoundCue],-memory)&&positive.Tone>0&&negative.Tone<0&&
                Near(positive.Reliability(SoundCue),negative.Reliability(SoundCue))&&
                positive.Mean[SoundCue]==memory&&positive.Evidence[SoundCue]==support&&positive.Episodes==8,
                "Aynı güvendeki zıt beklentiler ayrı kalıyor ve tekrar okumak kanıt üretmiyor");
        }
        static AffectiveMemory OffsetOutcomes(int length,double credit,double centre,double spread){
            var a=new AffectiveMemory();
            for(int j=0;j<length;j++){
                double v=centre+spread*((j%2==0)?1:-1);
                a.Observe(SoundCue,.5*Math.Log((1+v)/(1-v)),1+j*2,credit,1);
            }
            return a;
        }
        static void OffsetStudy(){
            int total=0,mismatch=0,steadyMismatch=0,reversed=0;
            double largest=0;
            foreach(double credit in new[]{.15,.5,1})
            foreach(int length in new[]{1,2,4,8,16,24,32,48,96})
            foreach(double centre in new[]{-.65,-.35,.35,.65})
            foreach(double spread in new[]{0,.1,.25}){
                var neutral=OffsetOutcomes(length,credit,0,spread);
                var shifted=OffsetOutcomes(length,credit,centre,spread);
                var mixed=OffsetOutcomes(length,credit,0,.25);
                double delta=Math.Abs(neutral.Reliability(SoundCue)-shifted.Reliability(SoundCue));
                if(delta>1e-7)mismatch++;
                if(spread==0){
                    if(delta>1e-7)steadyMismatch++;
                    if(length>=2&&shifted.Reliability(SoundCue)<mixed.Reliability(SoundCue)-1e-7)reversed++;
                }
                largest=Math.Max(largest,delta);total++;
            }
            Console.WriteLine("    Tutarlılık · {0}/{1} kayma, sabit {2}, ters sıralama {3}, en büyük fark {4:E3}",
                mismatch,total,steadyMismatch,reversed,largest);
            Check(total==324&&mismatch==0&&reversed==0,
                "Eşit dağılım başka düzeye taşınınca güven değişmiyor ve karışık sonuçlar sabiti geçmiyor");
        }
        static void WeightedConsistency(){
            int cases=0,wrong=0,leaks=0;
            double worst=0,worstMu=0;
            foreach(int seed in new[]{7721,32983,129007})
            for(int cue=0;cue<SensoryCircuit.Channels;cue++){
                var random=new Random(seed+cue);
                var m=new AffectiveMemory();
                double support=0,centre=0,sum=0;
                for(int i=0;i<192;i++){
                    double c=i%17==0?0:i%13==0?1e-7:.01+random.NextDouble()*1.4;
                    double plasticity=i%11==0?0:.15+random.NextDouble()*2.5;
                    double outcome=(i<48?.75:i<96?-.75:i<144?.03:(i%2==0?4:-4))+.2*(random.NextDouble()-.5);
                    double rate=Math.Min(.35,.19*Math.Min(1,c)*plasticity);
                    // Independent decayed, weighted, centred sum of squares.
                    // Do not derive the reference from the stored moments.
                    if(rate>0){
                        double old=support*(1-rate),value=Math.Tanh(outcome);
                        double next=old+rate,delta=value-centre;
                        sum=(1-rate)*sum+delta*delta*rate*(old/next);
                        centre+=delta*rate/next;
                        support=next;
                    }
                    m.Observe(cue,outcome,2*i+1,c,plasticity);
                    double expected=support>0?support*(1-Math.Sqrt(Math.Max(0,sum/support))):0;
                    double actual=m.Reliability(cue),err=Math.Abs(actual-expected);
                    if(err>1e-7)wrong++;
                    worst=Math.Max(worst,err);worstMu=Math.Max(worstMu,Math.Abs(m.Mean[cue]-support*centre));
                    if(!m.Valid()||actual<0||actual>m.Evidence[cue]+1e-10||m.Reliability((cue+1)%SensoryCircuit.Channels)!=0||
                        Math.Abs(m.Evidence[cue]-support)>1e-10||m.Gain(cue,2*i+1)<.84-1e-10)leaks++;
                    cases++;
                }
            }
            Console.WriteLine("    Ağırlıklı ölçüm · {0}/{1} sapma, en büyük güven farkı {2:E3}, ortalama farkı {3:E3}",
                wrong,cases,worst,worstMu);
            Check(cases==5760&&wrong==0&&leaks==0&&worstMu<1e-12,
                "On kanalda eşit olmayan ve sıfır ağırlıklar ayrı hesaplanan dağılımla uyuşuyor");
        }
        static void ConsistencyReversal(){
            foreach(string mode in new[]{"reversal","outlier"}){
                int n=0,switches=0,longest=0,missed=0,anomaly=0;
                double after=0,last=0;
                foreach(int size in new[]{4,8,16,32,64})
                foreach(double credit in new[]{.1,.3,.6,1.0})
                foreach(double level in new[]{-.8,-.3,0,.3,.8})
                foreach(double plasticity in new[]{.65,1,1.35}){
                    var net=new SensoryCircuit();int crossing=-1;
                    for(int i=0;i<size+32;i++){
                        bool flipped=(mode=="reversal"&&i>=size)||(mode=="outlier"&&i==size);
                        double v=flipped?-level:level;
                        int target=flipped?BeakCue:HeadCue;
                        var current=net.Find(-1,SoundCue);
                        double loss=current==null?1:current.Error(new SensoryPulse(target,.5));
                        if(i>=size)after+=loss/32;
                        double t=i*2;var seq=new SensoryTrace();
                        seq.Sample(net,t,0,plasticity);
                        seq.Sample(net,t+.1,1<<SoundCue,plasticity);
                        seq.Sample(net,t+.3,0,plasticity);
                        seq.Sample(net,t+.6,1<<target,plasticity);
                        seq.Sample(net,t+.8,0,plasticity);
                        net.Affect.Observe(SoundCue,.5*Math.Log((1+v)/(1-v)),t+.9,credit,1);
                        var path=net.Find(-1,SoundCue);
                        if(path==null||path.Trials!=i+1||!net.Valid())throw new Exception("Sonuç başına tek duyusal sınama bekleniyordu");
                        double head=path.Weights[HeadCue],beak=path.Weights[BeakCue];
                        if(i==size&&beak>head)anomaly++;
                        if(i>=size&&beak>head&&crossing<0)crossing=i-size+1;
                        if(i==size+31)last+=mode=="reversal"?beak:head;
                    }
                    if(crossing>0){switches+=crossing;longest=Math.Max(longest,crossing);}
                    else missed++;
                    n++;
                }
                Console.WriteLine("    {0} · {1} dizi, hata {2:F7}, son destek {3:F6}, ortalama geçiş {4:F3}",
                    mode,n,after/n,last/n,switches/(double)n);
                if(mode=="reversal")
                    Check(n==300&&missed==0&&longest<=8&&last/n>.98&&after/n<.102,
                        "Değişen duyusal ilişkinin yönü bütün dizilerde yeniden öğreniliyor");
                else Check(n==300&&anomaly==0&&missed==n&&last/n>.99&&after/n<.04,
                    "Tek karşı örnek kurulmuş ilişkiyi ters çevirmiyor");
            }
        }
        static void ConsistencyContext(){
            foreach(string mode in new[]{"stable","switch","noisy","independent"}){
                double error=0,support=0,advantage=0,late=0;int n=0,correct=0,unstable=0;
                foreach(int prior in new[]{6,20,50})foreach(int seed in new[]{731,733,739,743})
                foreach(double intensity in new[]{-.93,-.42,.18,.67,.86})
                foreach(double plasticity in new[]{.7,1.2})foreach(int variant in new[]{1,2,3}){
                    var rng=new Random(seed+variant*911);
                    var c=new SensoryCircuit();
                    for(int i=0;i<prior+48;i++){
                        double time=100+3*i;var seq=new SensoryTrace();
                        int first=i%2==0?FaceCue:SoundCue;
                        bool side=first==FaceCue;
                        if(mode=="switch"&&i>=prior)side=!side;
                        if(mode=="noisy"&&rng.NextDouble()<.18)side=!side;
                        if(mode=="independent")side=rng.NextDouble()<.5;
                        int target=side?BeakCue:HeadCue;
                        var prediction=new double[2*SensoryCircuit.Channels];c.Predict(first,NearCue,prediction);
                        if(i>=prior){
                            double loss=0,sum=0;
                            for(int k=0;k<prediction.Length;k++){sum+=prediction[k];double d=prediction[k]-(k==target?1:0);loss+=d*d;}
                            loss=.5*(loss+(1-sum)*(1-sum));
                            error+=loss/48;if(i>=prior+32)late+=loss/16;
                        }
                        seq.Sample(c,time,0,plasticity);seq.Sample(c,time+.1,1<<first,plasticity);
                        seq.Sample(c,time+.3,0,plasticity);seq.Sample(c,time+.55,1<<NearCue,plasticity);
                        seq.Sample(c,time+.75,0,plasticity);seq.Sample(c,time+.95,1<<target,plasticity);
                        seq.Sample(c,time+1.1,0,plasticity);
                        double credit=variant==1?.07:variant==2?.92:rng.NextDouble();
                        double level=intensity*(side?1:-1);
                        c.Affect.Observe(NearCue,.5*Math.Log((1+level)/(1-level)),time+1.3,credit,plasticity);
                    }
                    var pair=c.Find(FaceCue,NearCue);
                    double a=PredictCue(c,FaceCue,NearCue,mode=="switch"?HeadCue:BeakCue,.4);
                    double b=PredictCue(c,FaceCue,NearCue,mode=="switch"?BeakCue:HeadCue,.4);
                    if(a>b)correct++;
                    if(!c.Valid())unstable++;
                    advantage+=pair.Influence;support+=a;n++;
                }
                Console.WriteLine("    {0} · {1} bağlam, hata {2:F7}, son 16 hata {3:F7}, bağlam etkisi {4:F6}, destek {5:F6}",
                    mode,n,error/n,late/n,advantage/n,support/n);
                if(n!=360||unstable!=0)throw new Exception("Bağlam deneyi eksik veya geçersiz");
                if(mode=="stable"||mode=="switch")
                    Check(correct==n&&advantage/n>.85&&support/n>.90&&late/n<.04,
                        "Bilgi taşıyan önceki duyumla iki farklı hedef ayrılıyor · "+mode);
                else if(mode=="independent")
                    Check(advantage/n<.01&&late/n<.28,"Bağımsız duyumlar güvenilir bağlama dönüşmüyor");
                else Check(advantage/n<.4&&late/n<.26,"Gürültülü eşleşme sürekli doğru bağlam kadar ağırlık almıyor");
            }
        }
    }
}
