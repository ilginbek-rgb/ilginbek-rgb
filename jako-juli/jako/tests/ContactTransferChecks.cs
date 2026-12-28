using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] TransferState(ContactTransfer p){
            return new[]{p.Mass,p.Mean,p.Speed,p.Spread,p.LastSpeed,p.Evidence,p.Squares,
                p.RegionalLoss,p.SharedLoss,p.GapSecond,p.Influence};
        }
        static void ContactTransferChecks(string dir){
            var repeated=new ContactLearning();
            for(int j=0;j<90;j++)repeated.Learn(HeadCue,.2,.6,1);
            var h=repeated.Transfer[HeadCue];
            Check(h.Evidence==0&&h.Spread==0&&h.Influence==0&&repeated.Expected(HeadCue,1)==0,
                "Tek hızın tekrarı başka bir hızda aktarım başarısı sayılmıyor");

            double before=repeated.Expected(HeadCue,.8),prior=h.Mean;
            repeated.Learn(HeadCue,.8,-.4,1);
            double weight=.21*.6;
            Check(Near(h.Evidence,weight)&&Near(h.Squares,weight*weight)&&
                Near(h.RegionalLoss,weight*(before+.4)*(before+.4))&&Near(h.SharedLoss,weight*(prior+.4)*(prior+.4)),
                "İlk hız değişimindeki iki hata aynı sonuçla ve olay öncesi tahminlerle ölçülüyor");
            for(int j=0;j<90;j++)repeated.Learn(HeadCue,.8,-.4,1);
            Check(Near(h.Evidence,weight)&&h.Influence==0&&repeated.Valid(),
                "İki uzun dizinin arasındaki tek hız değişimi yalnız bir karşılaştırma sağlıyor");

            var speeds=new[]{.05,.95,.25,.75,.35,.65,.14,.86};
            int sites=0;
            for(int site=0;site<ContactLearning.Count;site++)foreach(int sign in new[]{-1,1}){
                var general=new ContactLearning();var local=new ContactLearning();
                for(int j=0;j<24;j++){
                    double v=speeds[j%speeds.Length];
                    general.Learn(site,v,.6*sign,1);local.Learn(site,v,.6*sign,1);
                    if(j<3&&general.Transfer[site].Influence!=0)throw new Exception("Erken aktarım");
                }
                var p=general.Transfer[site];
                var snapshot=TransferState(p);
                if(p.Influence<.1||general.Expected((site+1)%ContactLearning.Count,.5)!=0)
                    throw new Exception("Bölgeye özgü aktarım");
                for(int j=0;j<=100;j++){
                    double v=j*.01;
                    if(!Near(general.Expected(site,v),general.Expected(site,v,local)))
                        throw new Exception("Aynı karşılaşma iki kere işlendi");
                }
                if(!snapshot.SequenceEqual(TransferState(p)))throw new Exception("Okuma aktarımı değiştirdi");
                for(int j=0;j<40;j++){
                    double v=speeds[j%speeds.Length];
                    general.Learn(site,v,(v<.5?.6:-.6)*sign,1);
                }
                if(!general.Valid()||p.Influence!=0||general.Expected(site,.1)*sign<.5||
                    general.Expected(site,.9)*sign>-.5||local.Expected(site,.9)*sign<=0||
                    !snapshot.SequenceEqual(TransferState(local.Transfer[site])))throw new Exception("Karşıt sonuçlar karıştı");
                sites++;
            }
            Check(sites==16,"Tüm bölgelerde ortak beklenti sonradan ayrışabiliyor, kişisel iz ve yinelenen okumalar bağımsız kalıyor");

            var narrow=new ContactLearning();
            for(int i=0;i<20;i++)narrow.Learn(HeadCue,i%2==0?.1:.45,.7,1);
            Check(narrow.Transfer[HeadCue].Influence>0&&narrow.Expected(HeadCue,1)==0&&
                narrow.Expected(HeadCue,.3)>0&&narrow.Expected(BeakCue,.3)==0,
                "Yavaş aralıkta yararlı aktarım denenmeyen hızlı uçta ve başka bölgede beklenti oluşturmuyor");
            ContactTransferForecasts();
            ContactTransferStore(dir,narrow);
        }

        static void ContactTransferForecasts(){
            double regional=0,transferred=0,noise=0,unrelated=0;
            int count=0;
            for(int seed=1;seed<=32;seed++){
                var speed=new Random(311*seed);var signs=new Random(353*seed);
                var stable=new ContactLearning();var random=new ContactLearning();
                for(int j=0;j<128;j++){
                    double x=speed.NextDouble();
                    if(j>=4){
                        // Identical weights and outcome history. Remove only
                        // the learned speed transfer for the reference read.
                        var a=stable.Transfer;var b=random.Transfer;
                        double learned=stable.Expected(HeadCue,x),nullValue=random.Expected(HeadCue,x);
                        stable.Transfer=random.Transfer=null;
                        double reference=stable.Expected(HeadCue,x),baseNull=random.Expected(HeadCue,x);
                        stable.Transfer=a;random.Transfer=b;
                        regional+=(reference-.6)*(reference-.6);transferred+=(learned-.6)*(learned-.6);
                        noise+=nullValue*nullValue;unrelated+=baseNull*baseNull;count++;
                    }
                    stable.Learn(HeadCue,x,.6,1);random.Learn(HeadCue,x,signs.Next(2)==0?.6:-.6,1);
                }
            }
            Console.WriteLine("    Hız aktarımı · {0} karşılaşma · sabit {1:F6} → {2:F6}, rastgele {3:F6} → {4:F6}",
                count,regional/count,transferred/count,unrelated/count,noise/count);
            Check(transferred<.9*regional&&noise<1.01*unrelated,
                "Ayrı dizilerde hızla değişmeyen sonuçların hatası azalıyor, rastgele sonuçlarda ek sapma sınırlı kalıyor");
        }

        static void ContactTransferStore(string dir,ContactLearning history){
            var b=Fresh();var person=new Person();b.People.Add(person);
            person.Contact=history;b.Mind.Senses.Contact.Transfer=null;
            var store=new Store(dir);store.Save(b);
            var copy=Store.Read(store.FileName);
            var read=copy.People.Single().Contact;
            Check(copy.Mind.Senses.Contact.Transfer==null&&read.Transfer.Count(p=>p!=null)==1&&
                TransferState(history.Transfer[HeadCue]).SequenceEqual(TransferState(read.Transfer[HeadCue])),
                "Aktarım geçmişi olmayan kayıt kanıtsız kalıyor, kişisel hata ölçümü eksiksiz saklanıyor");
            var measured=read.Transfer[HeadCue];
            double speed=measured.LastSpeed;measured.LastSpeed=double.NaN;
            bool bad=!read.Valid();measured.LastSpeed=speed;
            double second=measured.GapSecond;measured.GapSecond=0;
            bad&=!read.Valid();measured.GapSecond=second;
            measured.Spread=1;bad&=!read.Valid();read.Transfer=new ContactTransfer[1];
            Check(bad&&!read.Valid(),"Geçersiz hız, hata momenti, dağılım ve eksik aktarım dizisi reddediliyor");
        }
    }
}
