using System;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void ContactConsistencyChecks(string dir){
            var h=new ContactHistory();
            h.Learn(0,1,.6,0,.2,.1);
            bool first=Near(h.RecentMass[0],.6)&&Near(h.RecentMean[0],.6)&&
                h.SlowLoss[0]==0&&h.RecentLoss[0]==0;
            h.Learn(0,1,-.4,0,.2,.1);
            Check(first&&Near(h.RecentMass[0],.84)&&Near(h.RecentMean[0],.6-.6/.84)&&
                Near(h.SlowLoss[0],.3)&&Near(h.RecentLoss[0],.3)&&h.Valid(2,1,0,0),
                "İlk sonuç sınama sayılmıyor, ikincisi iki önceki tahmine göre aynı ağırlıkla ölçülüyor");

            var a=new ContactHistory();var b=new ContactHistory();
            for(int j=0;j<80;j++){
                double value=j%2==0?.6:-.6;
                a.Learn(1,1,value,0,.2,.2);
                b.Learn(1,1,value,0,.2,.2);
            }
            var before=ContactHistoryState(a);
            bool idle=a.Learn(1,0,1,1,.2,.2)==.2&&before.SequenceEqual(ContactHistoryState(a));
            // Hold the independent residual correction at zero so only
            // the comparison of the two prior forecasts can change gain.
            double left=a.Learn(1,1,-.6,0,.2,.2),right=b.Learn(1,1,.6,0,.2,.2);
            Check(idle&&left==right&&left>0&&left<.1&&a.RecentLoss[1]<b.RecentLoss[1],
                "Aynı geçmiş bu karşılaşmada aynı kazancı veriyor, yeni hata sonraki karşılaştırmaya kalıyor");
            for(int j=0;j<6;j++)a.Learn(1,1,-.6,0,.2,.2);
            double restored=a.Learn(1,1,-.6,0,.2,.2);
            Check(a.RecentLoss[1]<a.SlowLoss[1]&&restored>left&&restored<=.5&&
                a.RecentMass[0]==0&&a.RecentMass[2]==0,
                "Dağınık geçmişten sonra isabetli yakın tahmin yalnız etkin kanalda düzeltmeyi hızlandırıyor");
            CompareContactConsistency();
            ContactRecoveryChecks();
            ContactConsistencyStore(dir);
        }

        static void CompareContactConsistency(){
            double loss=0,reference=0,late=0;
            int samples=0;
            foreach(double x in new[]{0,.25,.5,.75,1.0}){
                double local=0,prior=0;
                for(int seed=1;seed<=48;seed++){
                    int site=seed%ContactLearning.Count;
                    var rng=new Random(13687*seed);
                    var trained=new ContactLearning();var control=new ContactLearning();
                    double target=seed%2==0?.6:-.6;
                    for(int j=0;j<192;j++){
                        if(j>=80&&j<160){
                            double p=trained.Expected(site,x),q=control.Expected(site,x);
                            local+=p*p;prior+=q*q;samples++;
                        }
                        if(j>=184)late=Math.Max(late,Math.Abs(trained.Expected(site,x)-target));
                        double outcome=j<160?(rng.Next(2)==0?.6:-.6):target;
                        // Keep the slow history, signed errors and transfer
                        // intact. Withhold only the new comparator's evidence.
                        if(control.Past!=null){
                            var h=control.Past[site];
                            foreach(var trace in new[]{h.RecentMass,h.RecentMean,h.RecentLoss,h.SlowLoss})
                                Array.Clear(trace,0,trace.Length);
                        }
                        trained.Learn(site,x,outcome,1);
                        control.Learn(site,x,outcome,1);
                    }
                    if(!trained.Valid()||!control.Valid())throw new Exception("Geçersiz karşılaştırma izi");
                }
                if(local>=prior)throw new Exception("Çelişkili sonuçlarda sapma azalmadı, hız "+x);
                loss+=local;reference+=prior;
            }
            Console.WriteLine("    Tutarlılık · {0} karşılaşma · sapma karesi {1:F6} → {2:F6}, geç fark {3:F6}",
                samples,reference/samples,loss/samples,late);
            Check(samples==19200&&loss<.65*reference&&late<.05,
                "Beş hız ve sekiz bölgede gürültüye uyum azalıyor, sonraki tutarlı sonuç öğrenilebiliyor");
        }

        static void ContactConsistencyStore(string dir){
            var bird=Fresh();var learning=bird.Mind.Senses.Contact;
            for(int j=0;j<64;j++)learning.Learn(HeadCue,1,j%2==0?.4:-.6,1);
            var store=new Store(dir);store.Save(bird);
            var doc=XDocument.Load(store.FileName);
            var names=new[]{"RecentMass","RecentMean","SlowLoss","RecentLoss"};
            doc.Descendants("ContactHistory").Elements().Where(e=>names.Contains(e.Name.LocalName)).Remove();
            doc.Save(store.FileName);
            var older=Store.Read(store.FileName).Mind.Senses.Contact;
            var h=older.Past[HeadCue];
            bool intact=h.RecentMass.All(x=>x==0)&&h.Mass[2]>0&&
                older.Expected(HeadCue,1)==learning.Expected(HeadCue,1)&&older.Valid();
            older.Learn(HeadCue,1,.4,1);
            Check(intact&&h.RecentMean[2]==.4&&h.RecentLoss[2]==0&&h.SlowLoss[2]==0&&older.Valid(),
                "Yalnız yavaş iz içeren kayda yakın geçmiş uydurulmuyor, ilk yeni sonuç puan almıyor");
            h.RecentMean[0]=.1;bool bad=!older.Valid();h.RecentMean[0]=0;
            h.SlowLoss[2]=double.NaN;bad&=!older.Valid();h.SlowLoss[2]=0;
            h.RecentLoss[2]=3;bad&=!older.Valid();h.RecentLoss[2]=0;
            h.RecentMass[0]=.1;bad&=!older.Valid();h.RecentMass[0]=0;
            h.RecentLoss=new double[2];bad&=!older.Valid();h.RecentLoss=new double[3];
            h.RecentMean=null;
            Check(bad&&!older.Valid(),"Kanıtsız, taşmış veya eksik kısa geçmiş reddediliyor");
        }
    }
}
