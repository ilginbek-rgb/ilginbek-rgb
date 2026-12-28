using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void ContactCorrectionChecks(){
            var trace=new ContactCorrection{Last=.6};
            double matched=trace.Observe(.6,1,0,0,.2);
            double opposite=trace.Observe(-.6,1,0,0,.2);
            double variation=trace.Variation;
            double another=trace.Observe(-.6,1,0,0,.2);
            double distant=trace.Observe(.3,1,1,0,.2);
            Check(Near(matched,1)&&opposite==0&&Near(variation,.144)&&
                Near(another,.6-.4*.144/(.144+.36))&&distant==0&&trace.Variation==0&&Near(trace.Last,.3),
                "Aynı yönlü iki hata öncekilerle ölçülüyor, değişkenlik sonraki karşılaşmaya kalıyor ve uzak hıza taşmıyor");

            var m=new ContactLearning();
            m.Learn(HeadCue,.25,.5,1);
            bool once=m.Detail[HeadCue].Errors==null;
            double broad=m.Expected(HeadCue,.25),fine=broad+.21*(.5-broad);
            m.Learn(HeadCue,.25,-.6,1);
            var d=m.Detail[HeadCue];
            bool twice=d.Errors.Variation==0&&Near(d.Errors.Last,(-.6-fine)*.21);
            var snapshot=ContactDetailState(d);
            for(int j=0;j<=100;j++)m.Expected(HeadCue,j/100.0);
            m.Learn(HeadCue,.25,double.NaN,1);m.Learn(HeadCue,.25,.3,0);
            Check(once&&twice&&snapshot.SequenceEqual(ContactDetailState(d))&&m.Episodes.Sum()==2&&m.Valid(),
                "İlk karşılaşma hata çifti üretmiyor, beklenti okumaları ve geçersiz sonuçlar hata izini değiştirmiyor");
            double saved=d.Errors.Last;
            d.Errors.Last=double.NaN;bool bad=!m.Valid();
            d.Errors.Last=2;bad&=!m.Valid();d.Errors.Last=saved;
            d.Errors.Variation=.001;bad&=!m.Valid();d.Errors.Variation=-.1;bad&=!m.Valid();
            d.Errors.Variation=0;
            Check(bad&&m.Valid(),"Desteği aşan, erken, negatif ve sayısal olmayan hata ölçüleri reddediliyor");

            var baseline=ContactCorrectionSeries(10,1);
            int sequences=0;
            foreach(int hz in new[]{10,20,40,120})foreach(int repeats in new[]{1,4}){
                var measured=ContactCorrectionSeries(hz,repeats);sequences++;
                if(measured.Zip(baseline,(x,y)=>Math.Abs(x-y)).Max()>1e-8)
                    throw new Exception("Düzeltme hızı kare sayısına bağlı");
            }
            Check(sequences==8,"Dört örnekleme hızında aynı kareyi dört kez okumak 14 dokunuşun hata izini değiştirmiyor");
            CompareContactCorrections();
        }

        static double[] ContactCorrectionSeries(int hz,int repeat){
            var b=Fresh();var s=b.Attention;int seed=b.Seed;var action=b.Action;
            var m=b.Mind.Senses.Contact;
            for(int j=0;j<14;j++){
                s.Clear();b.Stress=.4;
                for(int i=0;i<=hz*4;i++){
                    double t=i/(double)hz;
                    SetAuditoryTime(b,100+j*6+t);
                    if(t>=2.5)b.Stress=j<10?.38:.42;
                    for(int r=0;r<repeat;r++){
                        s.Touch.Sample(new System.Windows.Point(60*Life.Unit(t-1),0),100,
                            t>1&&t<=2?0:1,t>1&&t<=2?ContactSite.Head:ContactSite.None,b.ObservationTime);
                        s.ObserveSenses(b,true,false);
                    }
                }
            }
            var d=m.Detail[HeadCue];
            if(m.Episodes.Sum()!=14||d.Errors==null||!m.Valid()||seed!=b.Seed||action!=b.Action||b.VocalMotif!=0)
                throw new Exception("Kesintisiz okşama sayısı veya eylem değişti");
            return ContactDetailState(d).ToArray();
        }

        static void CompareContactCorrections(){
            double[] loss=new double[2],drift=new double[2];
            int n=0;
            for(int k=1;k<=64;k++){
                var rnd=new Random(3457*k);var noise=new Random(4703*k);
                var m=new[]{new ContactLearning(),new ContactLearning()};
                var control=new[]{new ContactLearning(),new ContactLearning()};
                int site=k%8;
                double turn=.18+.6*rnd.NextDouble(),sign=(k/8)%2==0?.6:-.6;
                double evidence=0;
                for(int j=0;j<410;j++){
                    double v=j>=320?.5*(1+turn):rnd.NextDouble();
                    double target=sign*(v>turn?1:-1)*(j>=320?-1:1);
                    double other=j>=320?(noise.Next(2)==0?-.6:.6):target;
                    for(int i=0;i<2;i++){
                        if(j>=322&&j<330){
                            double miss=m[i].Expected(site,v)-target;
                            loss[i]+=miss*miss;
                            if(i==0)n++;
                        }
                        if(j>=360){
                            double p=control[i].Expected(site,v);
                            drift[i]+=p*p;
                        }
                        // Disable only the preceding fine error in the reference learner.
                        if(i==0&&j>0){
                            m[i].Detail[site].Errors=null;
                            control[i].Detail[site].Errors=null;
                        }
                        m[i].Learn(site,v,target,1);control[i].Learn(site,v,other,1);
                    }
                    if(j==320)evidence=m[1].Detail[site].Evidence;
                    if(j>320&&m[1].Detail[site].Evidence!=evidence)throw new Exception("Hız aktarımı tekrardan beslendi");
                }
                if(!m[0].Detail[site].Mass.SequenceEqual(m[1].Detail[site].Mass)||
                    !m.All(a=>a.Valid()&&a.Episodes.Sum()==410)||!control.All(a=>a.Valid()))
                    throw new Exception("Düzeltme maruziyeti veya kaydı değiştirdi");
            }
            Console.WriteLine("    Ardışık hata · {0} tahmin · değişim {1:F6} → {2:F6}, rastgele {3:F6} → {4:F6}",
                n,loss[0]/n,loss[1]/n,drift[0]/3200,drift[1]/3200);
            Check(n==512&&loss[1]<.85*loss[0]&&drift[1]<=drift[0],
                "Sekiz bölgede ardışık hatalar daha çabuk düzeliyor, rastgele sonuçlarda sıfırdan sapma artmıyor");
        }
    }
}
