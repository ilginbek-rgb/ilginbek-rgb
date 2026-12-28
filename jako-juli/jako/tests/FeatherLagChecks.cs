using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Receptor-only fixture. The same pressure and travel can accompany
        // either sign of feedback, no change, or a change at a different time.
        static double FeatherFeedback(FeatherPrediction p,int length,int phase,double initial,
            double signal,double outcome,double rate,double noise,Random rng,bool sliding=true)
        {
            var rest=new FeatherContact.Reading();
            p.Observe(true,rest,initial,signal,signal,rate);
            double reading=signal;
            for(int t=0;t<=length;t++){
                double progress=phase==0?1:phase==1?(t>=length-1?1:0):Math.Min(1,(t+1.0)/length);
                double latent=initial*(1-outcome*progress);
                double prior=reading;
                signal+=rate*(latent-signal);
                reading=Life.Unit(signal+(rng==null?0:noise*(2*rng.NextDouble()-1)));
                var input=t==length?rest:new FeatherContact.Reading{Load=.75,Travel=sliding?.04/length:0};
                // Keep the starting strain fixed. The answer is available only in the signal.
                p.Observe(true,input,initial,prior,reading,rate);
            }
            return p.LastError;
        }

        static void FeatherLagChecks(){
            int clean=0,noisy=0;
            var rng=new Random(519);
            foreach(double noise in new[]{0.0,.00005,.0005})
            foreach(double strain in new[]{.015,.6})
            foreach(bool unchanged in new[]{true,false}){
                double error=0;int runs=0;
                foreach(int len in new[]{2,4,8,12,20})foreach(double start in new[]{.35,.60,.75})
                foreach(double amount in new[]{.001,.02,.12,.4})
                foreach(double sign in new[]{1.0,-1})foreach(int phase in new[]{0,1,2})for(int rep=0;rep<8;rep++){
                    double target=unchanged?0:amount*sign;
                    var p=new FeatherPrediction();
                    double result=FeatherFeedback(p,len,phase,strain,start,target,.15,noise,rng);
                    if(p.Bouts!=1||!p.Valid()||(noise==0&&Math.Abs(result-target)>1e-10))
                        throw new Exception("Tüy sinyali zamanlama / işaret");
                    error+=Math.Abs(result-target);runs++;
                }
                error/=runs;
                if(noise==0)clean+=runs;
                else{
                    noisy+=runs;
                    double limit=strain==.015?(unchanged?.014:.071):(unchanged?.00035:.003);
                    if(error>limit)throw new Exception("Gürültülü tüy alıcısı "+strain+" / "+unchanged+" / "+error);
                }
            }
            Check(clean==11520&&noisy==23040,"Tüy alıcısı · erken, geç ve dağıtılmış değişim aynı sonucu veriyor, 23040 gürültülü örnekte hata sınırlı");
            FeatherFeedbackContrast();
            FeatherFeedbackRecovery();
            FeatherFeedbackPath();
            FeatherRateComparison();
        }

        // Independent onset times, durations and initial afferents. Include
        // very weak signals, for which a direct inverse can be worse than lag.
        static void FeatherRateComparison(){
            int runs=0;
            foreach(double rate in new[]{.05,.15,.40})foreach(bool low in new[]{true,false})
            foreach(bool unchanged in new[]{false,true}){
                double previous=0,current=0;
                for(int j=0;j<5;j++){
                    var rng=new Random(47137+107*j);
                    for(int k=0;k<800;k++){
                        double strain=low?.015+rng.NextDouble()*.02:.15+rng.NextDouble()*.5;
                        double expected=rng.NextDouble(),signal=expected,reading=signal;
                        double change=unchanged?0:.8*rng.NextDouble()-.4;
                        int len=rng.Next(1,23),when=rng.Next(len);
                        var p=new FeatherPrediction();var rest=new FeatherContact.Reading();
                        p.Observe(true,rest,strain,signal,signal,rate);
                        for(int t=0;t<=len;t++){
                            double prior=reading;
                            signal+=rate*(strain*(t>=when?1-change:1)-signal);
                            expected+=rate*(strain-expected);
                            reading=Life.Unit(signal+.0005*(2*rng.NextDouble()-1));
                            var contact=new FeatherContact.Reading{Load=.65,Travel=t==when?.04:0};
                            p.Observe(true,t==len?rest:contact,strain,prior,reading,rate);
                        }
                        if(p.Bouts!=1||!p.Valid())throw new Exception("Geçersiz tüy tahmini");
                        previous+=Math.Abs(change-Math.Max(-1,Math.Min(1,(expected-reading)/strain)));
                        current+=Math.Abs(change-p.LastError);runs++;
                    }
                }
                if(!(current<previous))throw new Exception("Tüy süzgeci "+rate+" / "+low+" / "+unchanged);
            }
            Check(runs==48000,"48000 bağımsız tüy ölçümünde 12 koşulun her birinde eski yönteme göre ortalama mutlak hata düştü");
        }

        static void FeatherFeedbackPath(){
            int runs=0;
            foreach(int wing in new[]{0,1})foreach(int length in new[]{2,8,20})
            foreach(double start in new[]{.35,.75}){
                // Independent arclength reference for the same pressure and
                // projected offsets on this shoulder's mesh.
                double slopeLength=0,dy=.04/(.75*1024);
                int side=wing==0?-1:1;
                double priorX=GreyMesh.Data.Profile.At(side,.60,-.068);
                for(int j=1;j<=1024;j++){
                    double x=GreyMesh.Data.Profile.At(side,.60+j*dy,-.068);
                    slopeLength+=Math.Sqrt(dy*dy+(x-priorX)*(x-priorX));priorX=x;
                }
                double expected=1-Math.Exp(-3.2*.75*slopeLength);
                double min=1,max=0;
                foreach(int phase in new[]{0,1,2,3}){
                    var b=Fresh();var f=b.Mind.Feathers;var choice=b.Action;int seed=b.Seed;
                    b.Time=100;f.Displacement[wing]=.6;f.Afferent[wing]=start;
                    double y=.60;
                    f.Contact.Observe(0,FeatherPoint(wing,y,0));
                    for(int second=0;second<=length+1;second++){
                        bool loaded=second>0&&second<=length;
                        bool moving=phase==0?second==1:phase==1?second==length:phase==2;
                        for(int i=1;i<=25;i++){
                            if(loaded&&moving&&i>1&&i<25&&(phase!=2||(i-2)%length==second-1))
                                y+=.04/(.75*23);
                            f.Contact.Observe(second+i/25.0,FeatherPoint(wing,y,loaded&&i<25?.75:0));
                        }
                        b.Time++;f.Tick(b);
                    }
                    var p=f.TouchPrediction[wing];
                    if(!f.Valid()||p.Bouts!=1||f.TouchPrediction[1-wing].Bouts!=0||choice!=b.Action||seed!=b.Seed)
                        throw new Exception("Tüy yolu bağımsızlığı");
                    if(phase==3){
                        if(p.SlideWeight!=0||Math.Abs(p.LastError)>.00002)throw new Exception("Hareketsiz tüyde sapma");
                    }else{
                        min=Math.Min(min,p.LastError);max=Math.Max(max,p.LastError);
                    }
                    runs++;
                }
                if(Math.Abs(min-expected)>.00004||Math.Abs(max-expected)>.00004||max-min>.000001)
                    throw new Exception("Aynı kaymanın zamanına göre öğrenme değişti");
            }
            Check(runs==48,"İki kanatta 48 temas yolunda eşit kayma benzer öğrenme veriyor, aynı basınçla sabit durma ayrılıyor");
        }

        static void FeatherFeedbackContrast(){
            var p=new FeatherPrediction();
            foreach(double rate in new[]{.04,.15,.5,1.0}){
                foreach(double change in new[]{.18,-.18,0}){
                    var trial=new FeatherPrediction();
                    double result=FeatherFeedback(trial,8,1,.5,.84,change,rate,0,null,false);
                    if(trial.Bouts!=1||Math.Abs(result-change)>1e-10||trial.SlideWeight!=0||
                        Math.Abs(trial.HoldWeight)>.1||trial.HoldWeight*change<0)
                        throw new Exception("Sabit basınçtan bağımsız alıcı geri bildirimi");
                }
            }
            for(int i=0;i<32;i++)FeatherFeedback(p,4,i%3,.6,.35,.2,.15,0,null);
            double previous=p.SlideWeight;
            var contact=new FeatherContact.Reading{Load=.75,Travel=.04};
            var rest=new FeatherContact.Reading();
            // A single deviant reading returns immediately to the expected value.
            // It cannot turn disagreement into an extinction trial.
            p.Observe(true,contact,.6,.6,.58,.15);
            p.Observe(true,rest,.6,.58,.6,.15);
            bool protectedTrace=p.Bouts==33&&previous>.05&&Math.Abs(p.SlideWeight-previous)<1e-12;
            for(int i=0;i<32;i++)FeatherFeedback(p,4,i%3,.6,.35,0,.15,0,null);
            double afterNeutral=p.SlideWeight;
            for(int i=0;i<32;i++)FeatherFeedback(p,4,i%3,.6,.35,-.2,.15,0,null);
            Check(protectedTrace&&Math.Abs(afterNeutral)<.01&&p.SlideWeight<-.05&&p.Bouts==97&&p.Valid(),
                "Tek çelişkili örnek izi silmiyor, tutarlı nötr sonuç zayıflatıyor, ters sonuç bağlantının işaretini değiştirebiliyor");
        }

        static void FeatherFeedbackRecovery(){
            int runs=0;
            foreach(string fault in new[]{"gap","nan","strain","zero","tiny","high","rate","previous","load","travel"}){
                var p=new FeatherPrediction{HoldWeight=.23,SlideWeight=-.12};
                var rest=new FeatherContact.Reading();
                var input=new FeatherContact.Reading{Load=.75,Travel=.04};
                p.Observe(true,rest,.6,.6,.6,.15);
                p.Observe(true,input,.6,.6,.57,.15);
                double rate=fault=="zero"?0:fault=="tiny"?1e-25:fault=="rate"?double.NaN:fault=="high"?1.01:.15;
                var end=rest;
                if(fault=="load")end.Load=double.PositiveInfinity;
                if(fault=="travel")end.Travel=double.NaN;
                p.Observe(fault!="gap",end,fault=="strain"?double.NaN:.6,
                    fault=="previous"?double.NaN:.57,fault=="nan"?double.NaN:.55,rate);
                p.Observe(true,input,.6,.55,.54,.15);
                p.Observe(true,rest,.6,.54,.53,.15);
                if(!p.Valid()||p.Bouts!=0||p.HoldWeight!=.23||p.SlideWeight!=-.12)
                    throw new Exception("Yarım geri bildirim öğrenildi "+fault);
                FeatherFeedback(p,4,1,.6,.6,.15,.15,0,null);
                if(p.Bouts!=1||!p.Valid())throw new Exception("Tüy geri bildirimi toparlanmadı");
                runs++;
            }
            Check(runs==10,"Eksik veya çözülemeyen son alıcı adımı öğrenilmiyor, ölçülmüş sessizlikten sonra yeni temas öğreniliyor");
        }
    }
}
