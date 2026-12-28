using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double[] ContactHistoryState(ContactHistory x){
            return x.Mass.Concat(x.Mean).Concat(x.Spread).Concat(x.Concentration)
                .Concat(x.RecentMean).Concat(x.RecentMass).Concat(x.SlowLoss).Concat(x.RecentLoss).ToArray();
        }

        static void ContactHistoryChecks(string dir){
            ContactConsistencyChecks(Path.Combine(dir,"tutarlilik"));
            var h=new ContactHistory();
            double first=h.Update(0,1,.6,-.4,.2,.1);
            double second=h.Update(0,1,.6,-.4,.2,.1);
            double q=(.95*.95+1)/(1.95*1.95);
            Check(first==.1&&second==.1&&Near(h.Mass[0],.0975)&&Near(h.Concentration[0],q)&&
                h.Mean[0]==.6&&h.Spread[0]==0&&h.Mass[1]==0&&h.Mass[2]==0,
                "Tek deneyim eski beklentiye güven sağlamıyor, eşit sonuçlar ayrı ve doğru ağırlıkla birikiyor");

            for(int j=0;j<52;j++)h.Update(0,1,.6,0,.2,.1);
            var prior=ContactHistoryState(h);
            double expected=.1+(.5-.1)*(1-h.Concentration[0]/h.Mass[0]);
            double none=h.Update(0,0,.6,-.4,.2,.1);
            bool same=prior.SequenceEqual(ContactHistoryState(h));
            double gain=h.Update(0,1,.6,-.4,.2,.1);
            double small=h.Update(0,1,.6,-.4,.00001,.00001);
            double contrary=h.Update(0,1,-.6,-.4,.2,.1);
            Check(none==.1&&same&&Near(gain,expected)&&gain>.1&&gain<=.5&&small<=.000030001&&contrary==.1,
                "Yavaş geçmiş yeni sonuç yazılmadan karşılaştırılıyor, zayıf girdi ve çelişen geçmiş gereksiz büyümüyor");

            var alternating=new ContactHistory();
            for(int j=0;j<80;j++)alternating.Update(1,1,j%2==0?.6:-.6,0,.2,.1);
            Check(alternating.Spread[1]>.34&&alternating.Update(1,1,0,.4,.2,.1)==.1&&
                alternating.Valid(81,0,1,0),"Yalnız ortalaması uyan dağınık geçmiş düzeltmeyi hızlandırmıyor");

            var standard=CursorTrial(20,100,1.2,0,false,"plain").Mind.Senses.Contact;
            var atStart=ContactHistoryState(standard.Past[HeadCue]);
            foreach(int hz in new[]{10,20,40,80,120})foreach(bool repeat in new[]{false,true}){
                var seen=CursorTrial(hz,100,1.2,0,false,"plain",0,false,repeat).Mind.Senses.Contact;
                if(seen.Episodes.Sum()!=1||seen.Past.Count(x=>x!=null)!=1||
                    atStart.Zip(ContactHistoryState(seen.Past[HeadCue]),(x,y)=>Math.Abs(x-y)).Max()>1e-8)
                    throw new Exception("Kare sayısı yavaş izi değiştirdi");
            }
            var interrupted=CursorTrial(40,100,1.2,0,false,"break").Mind.Senses.Contact;
            Check(interrupted.Past==null&&standard.Valid(),"Beş örnekleme hızında tekrarlı tek temas bir yavaş iz bırakıyor, kesilen temas bırakmıyor");

            var boundary=new ContactLearning();
            foreach(double x in new[]{.5-1e-14,.5,.5+1e-14})boundary.Learn(HeadCue,x,.3,1);
            var trace=boundary.Past[HeadCue];
            bool exact=trace.Mass[0]==0&&trace.Mass[2]==0&&boundary.Transfer[HeadCue].Evidence==0;
            boundary.Learn(HeadCue,.5000001,.3,1);
            Check(exact&&trace.Mass[2]>0&&trace.Mass[0]==0&&boundary.Valid(),
                "Hız merkezindeki yuvarlama kalıntısı yeni kanal açmıyor, küçük gerçek fark korunuyor");

            CompareContactHistory();
            ContactHistoryStore(dir);
        }

        static void CompareContactHistory(){
            double loss=0,baseLoss=0,early=0,baseEarly=0,noise=0,baseNoise=0;
            int samples=0;
            for(int seed=1;seed<=64;seed++){
                int site=seed%ContactLearning.Count,span=2*(1+seed%6);
                double sign=seed%2==0?1:-1;
                var rng=new Random(8933*seed);var signs=new Random(11771*seed);
                var trained=new ContactLearning();var control=new ContactLearning();
                var random=new ContactLearning();var reference=new ContactLearning();
                for(int j=-56;j<span+12;j++){
                    double speed=rng.NextDouble();
                    double result=sign*(j>=0&&j<span&&speed>.5?-.6:.6);
                    double unrelated=signs.Next(2)==0?-.6:.6;
                    if(j>=0){
                        double a=trained.Expected(site,speed)-result,b=control.Expected(site,speed)-result;
                        if(j>=span){loss+=a*a;baseLoss+=b*b;samples++;}
                        else{early+=a*a;baseEarly+=b*b;}
                        double c=random.Expected(site,speed),d=reference.Expected(site,speed);
                        noise+=c*c;baseNoise+=d*d;
                    }
                    // Withhold only the slow trace in the comparison networks.
                    control.Past=null;reference.Past=null;
                    control.Learn(site,speed,result,1);trained.Learn(site,speed,result,1);
                    reference.Learn(site,speed,unrelated,1);random.Learn(site,speed,unrelated,1);
                }
                if(!trained.Valid()||!random.Valid())throw new Exception("Geçersiz yavaş temas izi");
            }
            Console.WriteLine("    Yavaş iz · {0} karşılaşma · geri dönüş {1:F6} → {2:F6}, geçici {3:F4}, ilgisiz {4:F4}",
                samples,baseLoss/samples,loss/samples,early/baseEarly,noise/baseNoise);
            Check(samples==768&&loss<.9*baseLoss&&early<1.04*baseEarly&&noise<1.04*baseNoise,
                "Geçici değişimden sonra tahmin hatası azalıyor, ilk uyum ve rastgele girdide sapma sınırlı kalıyor");
        }

        static void ContactHistoryStore(string dir){
            var b=Fresh();var p=new Person();b.People.Add(p);
            var shared=b.Mind.Senses.Contact;var person=p.Contact=new ContactLearning();
            for(int j=0;j<36;j++){
                shared.Learn(HeadCue,j/35.0,.6,1);
                person.Learn(HeadCue,j/35.0,-.4,1);
            }
            var snapshot=ContactHistoryState(shared.Past[HeadCue]);
            var local=ContactHistoryState(person.Past[HeadCue]);
            for(int j=0;j<=1000;j++)shared.Expected(HeadCue,j/1000.0,person);
            shared.Learn(HeadCue,.5,double.NaN,1);
            shared.Learn(HeadCue,.5,1,0);
            var store=new Store(dir);store.Save(b);var copy=Store.Read(store.FileName);
            Check(snapshot.SequenceEqual(ContactHistoryState(copy.Mind.Senses.Contact.Past[HeadCue]))&&
                local.SequenceEqual(ContactHistoryState(copy.People[0].Contact.Past[HeadCue]))&&
                shared.Past[HeadCue].Mean.All(x=>x>0)&&person.Past[HeadCue].Mean.All(x=>x<0),
                "Okuma, geçersiz girdi ve kayıt dönüşünde kişi ve bölge geçmişleri ayrı kalıyor");

            double before=shared.Expected(HeadCue,.7);
            shared.Past=null;store.Save(b);
            var older=Store.Read(store.FileName).Mind.Senses.Contact;
            bool empty=older.Past==null&&before==older.Expected(HeadCue,.7);
            older.Learn(HeadCue,.5,.5,1);
            var h=older.Past[HeadCue];
            Check(empty&&older.Valid()&&h.Concentration[1]==1&&Near(h.Mass[1],.0525)&&
                h.Mass[0]==0&&h.Mass[2]==0,"Eski kayda geçmiş eklenmiyor, ilk yeni sonuç yalnız etkin hızda birikiyor");

            h.Mean[0]=.01;bool bad=!older.Valid();h.Mean[0]=0;
            h.Concentration[1]=0;bad&=!older.Valid();h.Concentration[1]=1;
            h.Spread[1]=.1;bad&=!older.Valid();h.Spread[1]=0;
            h.Mass[1]=double.NaN;bad&=!older.Valid();h.Mass[1]=.0525;
            h.Mean=null;bad&=!older.Valid();
            older.Past=new ContactHistory[1];
            Check(bad&&!older.Valid(),"Kanıtsız geçmiş, geçersiz varyans, bozuk kanal ve eksik bölge dizisi reddediliyor");
        }
    }
}
