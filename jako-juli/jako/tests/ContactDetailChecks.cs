using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] ContactDetailState(ContactDetail d){
            return d.Mass.Concat(d.Mean).Concat(new[]{d.Evidence,d.Squares,d.BroadLoss,
                d.FineLoss,d.GapSecond,d.Influence,d.Errors==null?0:1,
                d.Errors==null?0:d.Errors.Last,d.Errors==null?0:d.Errors.Variation})
                .Concat(d.Fields==null?new double[0]:d.Fields.SelectMany(FullFieldState).ToArray()).ToArray();
        }
        static void ContactDetailChecks(string dir){
            ContactConfidenceChecks(System.IO.Path.Combine(dir,"alanlar"));
            ContactCorrectionChecks();
            var m=new ContactLearning();
            m.Learn(HeadCue,.25,.6,1);
            var d=m.Detail[HeadCue];
            bool first=d.Mass[4]==.21&&d.Mean[4]==.6&&d.Mass.Sum()==.21&&d.Evidence==0;
            double broad=m.Expected(HeadCue,.28125),fine=broad+.105*(.6-broad);
            double a=(broad+.3)*(broad+.3),b=(fine+.3)*(fine+.3),w=.21/8*.105*.5;
            m.Learn(HeadCue,.28125,-.3,1);
            Check(first&&Near(d.Mass[5],.105)&&Near(d.Evidence,w)&&Near(d.Squares,w*w)&&
                Near(d.BroadLoss,a*w)&&Near(d.FineLoss,b*w)&&Near(d.GapSecond,w*(a-b)*(a-b))&&d.Influence==0,
                "İki komşu hız alanı tek sonucu paylaşıyor, iki tahmin de sonuç öğrenilmeden puanlanıyor");
            for(int j=0;j<90;j++)m.Learn(HeadCue,.28125,-.3,1);
            var held=new ContactLearning();
            for(int j=0;j<80;j++)held.Learn(HeadCue,.3125+(j%2==0?1e-14:-1e-14),.6,1);
            var h=held.Detail[HeadCue];
            Check(m.Valid()&&Near(d.Evidence,w)&&d.Influence==0&&h.Mass.Count(v=>v>0)==1&&
                h.Evidence==0&&held.Expected(HeadCue,1)==0&&held.Valid(),
                "Aynı hız ve yuvarlama kalıntısı yeni bir hız ayrımı için kanıt oluşturmuyor");
            var anchors=new ContactLearning();
            for(int j=0;j<24;j++){
                anchors.Learn(HeadCue,0,.8,1);anchors.Learn(HeadCue,1,.8,1);
                anchors.Learn(BeakCue,0,.8,1);anchors.Learn(BeakCue,.5,-.8,1);anchors.Learn(BeakCue,1,.8,1);
            }
            Check(anchors.Valid()&&anchors.Detail[HeadCue].Evidence==0&&anchors.Detail[BeakCue].Evidence==0&&
                anchors.Expected(HeadCue,0)==anchors.Expected(HeadCue,.125),
                "Yalnız eski hız merkezlerinde öğrenmek aralarında yeni bir ayrım oluştuğunu doğrulamıyor");

            var x=new Random(68);var general=new ContactLearning();var person=new ContactLearning();
            for(int j=0;j<320;j++){
                double v=x.NextDouble(),value=.7*Math.Cos(3*v*Math.PI);
                general.Learn(HeadCue,v,value,1);person.Learn(HeadCue,v,value,1);
            }
            var past=ContactDetailState(person.Detail[HeadCue]);
            double learned=general.Detail[HeadCue].Influence;
            for(int j=0;j<=16;j++){
                double v=j/16.0;
                if(!Near(general.Expected(HeadCue,v),general.Expected(HeadCue,v,person))||
                    Math.Abs(general.Expected(HeadCue,v-1e-9)-general.Expected(HeadCue,v+1e-9))>1e-6)
                    throw new Exception("Kesikli veya yinelenmiş yerel tahmin");
            }
            double weakened=1;
            for(int j=320;j<800;j++){
                double v=x.NextDouble();
                general.Learn(HeadCue,v,-.7*Math.Cos(3*v*Math.PI),1);
                if(j==350)weakened=general.Detail[HeadCue].Influence;
            }
            Check(learned>.5&&weakened<.1&&general.Detail[HeadCue].Influence>.5&&
                general.Expected(HeadCue,0)<-.35&&general.Expected(HeadCue,0,person)>.35&&
                general.Expected(BeakCue,0)==0&&general.Episodes.Sum()==800&&person.Episodes.Sum()==320&&
                past.SequenceEqual(ContactDetailState(person.Detail[HeadCue]))&&general.Valid()&&person.Valid(),
                "Önce yararlı hız ayrımı ters sonuçlarla zayıflayıp yeniden öğreniliyor, kişisel iz ayrı kalıyor");
            ContactDetailForecasts();
            ContactDetailStore(dir,general,person);
        }
        static void ContactDetailForecasts(){
            double old=0,current=0,unrelated=0,noise=0;
            int n=0;
            for(int k=1;k<=32;k++){
                var rnd=new Random(1847*k);var random=new Random(2027*k);
                int site=k%ContactLearning.Count;
                var m=new ContactLearning();var nullModel=new ContactLearning();
                double turn=.16+.68*rnd.NextDouble(),sign=(k/8)%2==0?.6:-.6;
                for(int j=0;j<240;j++){
                    double v=rnd.NextDouble(),target=sign*Math.Tanh((v-turn)*13);
                    if(j>=160){
                        double learned=m.Expected(site,v),none=nullModel.Expected(site,v);
                        var detail=m.Detail;var control=nullModel.Detail;
                        m.Detail=nullModel.Detail=null;
                        double prior=m.Expected(site,v),baseNull=nullModel.Expected(site,v);
                        m.Detail=detail;nullModel.Detail=control;
                        current+=(learned-target)*(learned-target);old+=(prior-target)*(prior-target);
                        noise+=none*none;unrelated+=baseNull*baseNull;n++;
                    }
                    m.Learn(site,v,target,1);
                    nullModel.Learn(site,v,random.Next(2)==0?-.6:.6,1);
                }
                if(!m.Valid()||!nullModel.Valid())throw new Exception("Hız ayrımı geçmişi");
            }
            Console.WriteLine("    Yakın hızlar · {0} karşılaşma · değişken {1:F6} → {2:F6}, rastgele {3:F6} → {4:F6}",
                n,old/n,current/n,unrelated/n,noise/n);
            Check(current<.6*old&&noise<=1.01*unrelated,
                "Sekiz bölgede yeni hızlarda tahmin hatası azalıyor, rastgele sonuçlarda ek sapma sınırlı kalıyor");
        }
        static void ContactDetailStore(string dir,ContactLearning general,ContactLearning person){
            var b=Fresh();var p=new Person{Contact=person};b.People.Add(p);
            b.Mind.Senses.Contact=general;
            var store=new Store(dir);store.Save(b);var copy=Store.Read(store.FileName);
            var m=copy.Mind.Senses.Contact;var d=m.Detail[HeadCue];
            Check(ContactDetailState(d).SequenceEqual(ContactDetailState(general.Detail[HeadCue]))&&
                ContactDetailState(copy.People.Single().Contact.Detail[HeadCue]).SequenceEqual(ContactDetailState(person.Detail[HeadCue])),
                "Genel ve kişisel hız alanları karşılaştırma ölçüleriyle ayrı kaydediliyor");
            double second=d.GapSecond;d.GapSecond=0;
            bool invalid=!m.Valid();d.GapSecond=second;
            double first=d.Mean[0];d.Mean[0]=double.NaN;
            invalid&=!m.Valid();d.Mean[0]=first;
            var mass=d.Mass;d.Mass=new double[3];
            invalid&=!m.Valid();d.Mass=mass;
            invalid&=!d.Valid(m.Episodes[HeadCue],0,1,1);
            m.Detail=new ContactDetail[1];
            Check(invalid&&!m.Valid(),"Tutarsız hata, geçersiz hız alanı ve eksik dizi kayıt doğrulamasından geçmiyor");
            general.Detail[HeadCue].Errors=null;
            double speed=general.Transfer[HeadCue].LastSpeed;
            double expected=general.Expected(HeadCue,speed);
            store.Save(b);
            var old=Store.Read(store.FileName).Mind.Senses.Contact;
            bool original=old.Detail[HeadCue].Errors==null&&old.Expected(HeadCue,speed)==expected;
            old.Learn(HeadCue,speed,-.8,1);
            Check(original&&old.Valid()&&old.Detail[HeadCue].Errors.Variation==0,
                "Önceki hız kaydının tahmini değişmiyor, eksik geçmiş için bir hata çifti uydurulmuyor");
            general.Detail=null;
            double prior=general.Expected(HeadCue,.4);
            store.Save(b);var legacy=Store.Read(store.FileName).Mind.Senses.Contact;
            bool preserved=legacy.Detail==null&&legacy.Expected(HeadCue,.4)==prior;
            legacy.Learn(HeadCue,.4,.5,1);
            Check(preserved&&legacy.Valid()&&Near(legacy.Detail[HeadCue].Mass.Sum(),.21)&&
                legacy.Detail[HeadCue].Evidence==0&&legacy.Expected(HeadCue,.4)==legacy.Expected(HeadCue,.4,new ContactLearning()),
                "Önceki kayda geçmiş hız ayrımı eklenmiyor, ilk yeni sonuç kendi doğrulaması sayılmıyor");
        }
    }
}
