using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] ContactErrorState(ContactError e){
            return e.Recent.Concat(e.Magnitude).Concat(e.Support).ToArray();
        }

        static void ContactErrorChecks(string dir){
            ContactHistoryChecks(Path.Combine(dir,"gecmis"));
            var same=new ContactError();var opposite=new ContactError();
            const double rate=.21;
            double first=same.Gain(1,1,.04,rate,rate);
            for(int i=1;i<40;i++)same.Gain(1,1,.04,rate,rate);
            for(int i=0;i<40;i++)opposite.Gain(1,1,-.04,rate,rate);
            double miss=same.Gain(1,1,-.9,rate,rate);
            double inverse=opposite.Gain(1,1,.9,rate,rate);
            double repeated=same.Gain(1,1,-.9,rate,rate);
            double contradicted=opposite.Gain(1,1,-.9,rate,rate);
            Check(first==rate&&Near(miss,inverse)&&miss>=.5*rate&&miss<rate&&repeated>rate&&
                repeated<=.5&&contradicted<rate&&same.Support[0]==0&&same.Support[2]==0,
                "Tek büyük sapma, ters işaretli hata ve yinelenen aynı yönlü hata ayrı değerlendiriliyor");

            int cases=0;
            for(int site=0;site<ContactLearning.Count;site++)foreach(int sign in new[]{-1,1})
            foreach(double speed in new[]{0.0,.5,1.0}){
                var general=new ContactLearning();var local=new ContactLearning();
                for(int i=0;i<40;i++){
                    general.Learn(site,speed,.6*sign,1);
                    local.Learn(site,speed,.6*sign,1);
                }
                double before=sign*general.Expected(site,speed);
                general.Learn(site,speed,-.6*sign,1);
                double after=sign*general.Expected(site,speed);
                for(int i=0;i<3;i++)general.Learn(site,speed,-.6*sign,1);
                if(!general.Valid()||!local.Valid()||before<.58||before-after>=.2||before<=after||
                    general.Expected(site,speed)*sign>=0||general.Expected(site,speed,local)*sign<.57||
                    general.Errors.Count(x=>x!=null)!=1||general.Errors[site].Support.Count(x=>x>0)!=1||
                    general.Episodes.Sum()!=44)throw new Exception("Temas sonucu güncellemesi yanlış kanala yayıldı");
                cases++;
            }
            Check(cases==48,"Sekiz bölgede tek aykırı sonuç geçmişi silmiyor, tekrarlanan değişim kişisel geçmişi bozmadan öğreniliyor");

            var b=Fresh();var p=new Person();b.People.Add(p);
            var shared=b.Mind.Senses.Contact;var person=p.Contact=new ContactLearning();
            for(int i=0;i<24;i++){
                shared.Learn(HeadCue,i/23.0,.6,1);
                person.Learn(HeadCue,i/23.0,-.3,1);
            }
            var observed=ContactErrorState(shared.Errors[HeadCue]);
            for(int i=0;i<1000;i++)shared.Expected(HeadCue,i/1000.0,person);
            shared.Learn(HeadCue,.5,double.NaN,1);
            shared.Learn(HeadCue,.5,.5,0);
            Check(observed.SequenceEqual(ContactErrorState(shared.Errors[HeadCue])),
                "Beklenti okumaları ve geçersiz sonuçlar hata geçmişini değiştirmiyor");
            var store=new Store(dir);store.Save(b);var copy=Store.Read(store.FileName);
            Check(observed.SequenceEqual(ContactErrorState(copy.Mind.Senses.Contact.Errors[HeadCue]))&&
                ContactErrorState(person.Errors[HeadCue]).SequenceEqual(ContactErrorState(copy.People[0].Contact.Errors[HeadCue])),
                "Genel ve kişisel hata izleri kayıt dönüşünde ayrı korunuyor");

            shared.Errors=null;
            double prior=shared.Expected(HeadCue,.4);
            store.Save(b);var legacy=Store.Read(store.FileName).Mind.Senses.Contact;
            bool clean=legacy.Errors==null&&prior==legacy.Expected(HeadCue,.4);
            legacy.Learn(HeadCue,1,.4,1);
            var error=legacy.Errors[HeadCue];
            Check(clean&&legacy.Valid()&&error.Support[0]==0&&error.Support[1]==0&&Near(error.Support[2],.21),
                "Eski kaydın ağırlıklarından hata geçmişi çıkarılmıyor, iz yeni deneyimle başlıyor");
            error.Recent[0]=.1;bool rejected=!legacy.Valid();error.Recent[0]=0;
            error.Support[0]=-.1;rejected&=!legacy.Valid();error.Support[0]=0;
            error.Magnitude[2]=double.NaN;rejected&=!legacy.Valid();error.Magnitude[2]=0;
            error.Recent=new double[2];rejected&=!legacy.Valid();
            legacy.Errors=new ContactError[ContactLearning.Count+1];
            Check(rejected&&!legacy.Valid(),"Kanıtsız, bozuk veya eksik temas hatası kayıtları reddediliyor");
        }
    }
}
