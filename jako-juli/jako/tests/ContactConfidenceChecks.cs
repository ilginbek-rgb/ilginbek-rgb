using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] ConfidenceState(ContactConfidence c){
            return c==null?new double[5]:new[]{c.Evidence,c.Squares,c.BroadLoss,c.FineLoss,c.GapSecond};
        }
        static double[] CalibrationState(ContactCalibration c){
            return c==null?new double[4]:new[]{c.Mass,c.Power,c.Excess,c.Peak};
        }
        static double[] FullFieldState(ContactConfidence c){
            return c==null?new double[13]:ConfidenceState(c).Concat(CalibrationState(c.Positive))
                .Concat(CalibrationState(c.Negative)).ToArray();
        }

        static void ContactConfidenceChecks(string dir){
            CheckRecentErrors();
            var m=new ContactLearning();
            m.Learn(HeadCue,.28125,.45,1);
            m.Learn(HeadCue,.28125,.6,1);
            var d=m.Detail[HeadCue];
            bool empty=d.Fields==null;
            double v=.296875,broad=m.Expected(HeadCue,v);
            double fine=broad+.25*d.Mass[4]*(d.Mean[4]-broad)+.75*d.Mass[5]*(d.Mean[5]-broad);
            double weight=.21/8*d.Mass[4]*.25;
            m.Learn(HeadCue,v,-.3,1);
            var left=d.Fields[4];var right=d.Fields[5];
            Check(empty&&d.Fields.Count(c=>c!=null)==2&&Near(left.Evidence,.25*weight)&&
                Near(right.Evidence,.75*weight)&&Near(left.Evidence+right.Evidence,d.Evidence)&&
                Near(left.BroadLoss,left.Evidence*(broad+.3)*(broad+.3))&&
                Near(right.FineLoss,right.Evidence*(fine+.3)*(fine+.3))&&
                left.Influence==0&&right.Influence==0&&m.Valid(),
                "İlk hız karşılaştırması önceki destekle iki alana paylaşılıyor, iki deneyim sayılmıyor");
            var frozen=d.Fields.SelectMany(ConfidenceState).ToArray();
            for(int j=0;j<90;j++){
                m.Expected(HeadCue,j/90.0);
                m.Learn(HeadCue,v,-.3,1);
            }
            Check(m.Valid()&&m.Episodes.Sum()==93&&frozen.SequenceEqual(d.Fields.SelectMany(ConfidenceState)),
                "Beklenti okumaları ve değişmeyen hız yerel ayrımın kanıtını çoğaltmıyor");

            var baseline=FieldContacts(20,1);
            foreach(int hz in new[]{20,40,80,120})foreach(int repeats in new[]{1,3}){
                var test=FieldContacts(hz,repeats);
                if(test.Length!=baseline.Length||test.Zip(baseline,(x,y)=>Math.Abs(x-y)).Max()>1e-8)
                    throw new Exception("Kare sayısı yerel karşılaştırmayı değiştirdi");
            }
            Check(baseline.Any(x=>x!=0),"Dört örnek hızında ve üçlü okumada 18 karşılaşma aynı alan kanıtını veriyor");
            CheckFieldRetention();
            CheckFieldStore(dir,m);
        }

        static double[] FieldContacts(int hz,int repeats){
            var b=Fresh();var s=b.Attention;int seed=b.Seed;var action=b.Action;
            var m=b.Mind.Senses.Contact;
            for(int j=0;j<18;j++){
                s.Clear();b.Stress=.4;
                for(int i=0;i<=hz*4;i++){
                    double t=i/(double)hz;
                    SetAuditoryTime(b,100+j*6+t);
                    if(t>=2.5)b.Stress=j%3==1?.42:.38;
                    var p=new Point(30*(1+j%3)*Life.Unit(t-1),0);
                    for(int r=0;r<repeats;r++){
                        s.Touch.Sample(p,100,t>1&&t<=2?0:1,t>1&&t<=2?ContactSite.Head:ContactSite.None,b.ObservationTime);
                        s.ObserveSenses(b,true,false);
                    }
                }
            }
            if(m.Episodes.Sum()!=18||!m.Valid()||seed!=b.Seed||action!=b.Action||b.VocalMotif!=0)
                throw new Exception("Alan karşılaştırması deneyim sayısını veya eylemi değiştirdi");
            return m.Detail[HeadCue].Fields.SelectMany(FullFieldState).ToArray();
        }

        static void CheckRecentErrors(){
            var field=new ContactConfidence();
            field.Calibrate(.4,.6,-.6);
            bool single=field.Discount(.6)==0&&field.Positive.Valid(2,.4);
            field.Calibrate(.4,.6,-.6);
            var t=field.Positive;
            double discount=field.Discount(.6);
            Check(single&&Near(t.Peak,.288)&&Near(t.Power,.2304)&&Near(t.Excess,.4608)&&
                Near(discount,.48)&&field.Discount(-.6)==0&&field.Discount(0)==0&&t.Valid(3,.4),
                "Tek büyük hata yeterli olmuyor, ikinci hatanın etkisi tahmin yönüne özgü kalıyor");
            var frozen=CalibrationState(t);
            for(int i=0;i<200;i++)field.Discount(i%2==0?.6:-.6);
            field.Calibrate(.4,-.6,.6);
            bool independent=CalibrationState(t).SequenceEqual(frozen)&&field.Discount(-.6)==0;
            for(int i=0;i<24;i++)field.Calibrate(.4,.6,.6);
            Check(independent&&field.Discount(.6)<.00001&&t.Valid(27,1),
                "Okuma ve karşı yöndeki sonuç eski hata izini beslemiyor, isabetli tahminlerle güven geri geliyor");
            var bad=new ContactCalibration{Mass=.5,Power=.2,Excess=.3,Peak=.15};
            bool invalid=!bad.Valid(2,1)&&!bad.Valid(4,.2)&&bad.Valid(4,1);
            bad.Peak=0;invalid&=!bad.Valid(4,1);
            bad.Peak=.15;bad.Excess=double.NaN;invalid&=!bad.Valid(4,1);
            bad.Excess=.3;bad.Power=.7;
            Check(invalid&&!bad.Valid(4,1),"Erken, eksik veya imkânsız hata izi yüklenemiyor");

            foreach(string mode in new[]{"random","swap","steady","one","unknown"}){
                double loss=0,prior=0,early=0,control=0,peak=0;int samples=0;
                for(int k=1;k<=64;k++){
                    var m=new ContactLearning();var baseline=new ContactLearning();
                    var rnd=new Random(9521*k);var noise=new Random(6181*k);
                    int site=k%8;double sign=(k/8)%2==0?1:-1;
                    for(int j=0;j<560;j++){
                        int i=rnd.Next(3);double v=(1+i)*.125+.04*(rnd.NextDouble()-.5);
                        if(k%2==1)v=1-v;
                        double target=.58*sign*(i==1?-1:1);
                        if(mode=="unknown"||mode=="random"&&j>=320)target=0;
                        if(mode=="one"&&j==320||mode=="swap"&&j>=320)target=-target;
                        double actual=target==0?(noise.Next(2)==0?1:-1)*.58:target;
                        if(j>=320){
                            double p=m.Expected(site,v),q=baseline.Expected(site,v);
                            peak=Math.Max(peak,Math.Abs(p-q));
                            if(j<370){early+=(p-target)*(p-target);control+=(q-target)*(q-target);}
                            else{loss+=(p-target)*(p-target);prior+=(q-target)*(q-target);samples++;}
                        }
                        m.Learn(site,v,actual,1);baseline.Learn(site,v,actual,1);
                        // Keep the entire old learner, dropping only the new traces.
                        var fields=baseline.Detail[site].Fields;
                        if(fields!=null)foreach(var f in fields)if(f!=null)f.Positive=f.Negative=null;
                    }
                    if(!m.Valid()||!baseline.Valid()||!m.Detail[site].Mean.SequenceEqual(baseline.Detail[site].Mean)||
                        !m.Detail[site].Mass.SequenceEqual(baseline.Detail[site].Mass)||m.Episodes.Sum()!=560)
                        throw new Exception("Güven düzeltmesi deneyim sayısını veya öğrenilmiş ortalamayı değiştirdi");
                }
                if(mode=="steady"||mode=="one"){
                    if(peak!=0)throw new Exception("Kararlı tahmin veya tek aykırı gözlemde ek değişiklik");
                }else if(mode=="swap"){
                    Check(early<control&&loss<=prior*1.01,"Karşıt ilişki öğrenilirken ilk 50 tahminin toplam hatası azalıyor");
                }else{
                    Console.WriteLine("    Belirsiz sonuç · {0} tahmin · {1:F6} → {2:F6}",samples,prior/samples,loss/samples);
                    Check(early<control&&loss<.85*prior,mode=="random"?
                        "Öngörülemez hâle gelen sonuçta sıfırdan sapma azalıyor":
                        "Baştan beri rastgele olan sonuçlarda güvenli görünen yanlış tahminler azalıyor");
                }
            }
        }

        static void CheckFieldRetention(){
            double kept=0,replaced=0,start=0,drop=0,end=0;int samples=0;
            for(int k=1;k<=64;k++){
                var m=new ContactLearning();var rnd=new Random(7831*k);
                int site=k%8;double sign=(k/8)%2==0?1:-1;
                var slots=Enumerable.Range(1,3).Select(i=>k%2==0?2*i:16-2*i).ToArray();
                double[] snapshot=null;
                for(int j=0;j<960;j++){
                    bool remote=j>=320&&j<520;
                    int i=rnd.Next(3);
                    double v=slots[i]/16.0;
                    if(remote)v=1-v;
                    double target=remote?0:sign*(i==1?-.6:.6)*(j>=520?-1:1);
                    m.Learn(site,v,target,1);
                    if(j!=319&&j!=519&&j!=535&&j!=959)continue;
                    var d=m.Detail[site];
                    var trace=slots.Select(n=>d.Fields[n]).ToArray();
                    double gain=trace.Average(c=>c.Evidence*c.Influence);
                    if(j==319){snapshot=trace.SelectMany(FullFieldState).ToArray();start+=gain;}
                    if(j==535)drop+=gain;
                    if(j==959)end+=gain;
                    if(j==519&&!snapshot.SequenceEqual(trace.SelectMany(FullFieldState)))
                        throw new Exception("Uzak hızlar önceden öğrenilmiş karşılaştırmayı değiştirdi");
                    if(j!=519&&j!=959)continue;
                    for(int q=0;q<slots.Length;q++){
                        double learned=m.Expected(site,slots[q]/16.0);
                        double expected=sign*(q==1?-.6:.6)*(j==519?1:-1);
                        double error=(learned-expected)*(learned-expected);
                        if(j==519){kept+=error;samples++;}
                        else replaced+=error;
                    }
                }
                if(!m.Valid()||m.Episodes.Sum()!=960||m.Expected((site+1)%8,.25)!=0)
                    throw new Exception("Hız kanıtı başka bir bölgeye taşındı");
            }
            Console.WriteLine("    Alan belleği · {0} tahmin, uzak hızdan sonra {1:F6}, tersine dönüş {2:F6}, yerel katkı {3:F4} → {4:F4} → {5:F4}",
                samples,kept/samples,replaced/samples,start/64,drop/64,end/64);
            Check(samples==192&&kept/samples<.045&&replaced/samples<.02&&drop<.85*start&&end>start,
                "Uzak hızdaki nötr deneyimler ayrımı koruyor, aynı aralıkta karşıt sonuçlar katkıyı azaltıp beklentiyi tersine çevirebiliyor");
        }

        static void CheckFieldStore(string dir,ContactLearning m){
            var b=Fresh();b.Mind.Senses.Contact=m;
            var d=m.Detail[HeadCue];var fields=d.Fields;
            var store=new Store(dir);
            d.Fields=null;
            double previous=m.Expected(HeadCue,.3);
            store.Save(b);
            var old=Store.Read(store.FileName).Mind.Senses.Contact;
            bool preserved=old.Detail[HeadCue].Fields==null&&old.Expected(HeadCue,.3)==previous;
            old.Learn(HeadCue,.28125,.4,1);
            Check(preserved&&old.Valid()&&old.Detail[HeadCue].Fields.Where(c=>c!=null).All(c=>c.Influence==0),
                "Eski kayıtta yerel karşılaştırma uydurulmuyor, tek yeni karşılaşma kendi doğrulaması sayılmıyor");
            d.Fields=new ContactConfidence[1];bool rejected=!m.Valid();d.Fields=fields;
            fields[0]=fields[4];rejected&=!m.Valid();fields[0]=null;
            fields[2]=fields[4];rejected&=!m.Valid();fields[2]=null;
            double second=fields[4].GapSecond;
            fields[4].GapSecond=double.NaN;rejected&=!m.Valid();
            fields[4].GapSecond=second;
            double e=fields[4].Evidence;fields[4].Evidence=.9;rejected&=!m.Valid();fields[4].Evidence=e;
            Check(rejected&&m.Valid(),"Eksik alan dizisi, desteksiz alan, geçersiz hata ve fazla kanıt kayıttan geçmiyor");
        }
    }
}
